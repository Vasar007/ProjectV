using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Authentication
{
    public sealed class JwtAuthenticationTests : ScenarioBaseTest
    {
        public JwtAuthenticationTests()
            : base(allowSignup: true)
        {
        }

        [Fact]
        public async Task Login_RegisteredUser_IssuesTokensAndGrantsAccessToRequests()
        {
            // Arrange.
            await RegisterUserAsync();

            // Act.
            using var login = await LoginAsync(AccountPassword);

            // Assert.
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            tokens.Should().NotBeNull();
            (tokens!.AccessToken?.Token).Should().NotBeNullOrWhiteSpace();
            (tokens.RefreshToken?.Token).Should().NotBeNullOrWhiteSpace();

            // Act.
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                CommunicationApi.BearerScheme, tokens.AccessToken!.Token
            );
            using var get = await Client.GetAsync(CommunicationApi.RequestsPath);
            using var content = CreateMalformedJson();
            using var post = await Client.PostAsync(CommunicationApi.RequestsPath, content);

            // Assert.
            using var scope = new AssertionScope();
            get.StatusCode.Should().Be(HttpStatusCode.OK);
            (await get.Content.ReadAsStringAsync()).Should().Contain("Process your data");
            post.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Requests_TokenFromAnotherSigningKey_IsRejected()
        {
            // Arrange.
            await RegisterUserAsync();
            using var login = await LoginAsync(AccountPassword);
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            string? token = tokens?.AccessToken?.Token;
            token.Should().NotBeNullOrWhiteSpace();
            var authorization = new AuthenticationHeaderValue(CommunicationApi.BearerScheme, token);
            Client.DefaultRequestHeaders.Authorization = authorization;
            await using var otherHost = CreateFactory();
            using var otherClient = otherHost.CreateClient();
            otherClient.DefaultRequestHeaders.Authorization = authorization;

            // Act.
            using var original = await Client.GetAsync(CommunicationApi.RequestsPath);
            using var other = await otherClient.GetAsync(CommunicationApi.RequestsPath);

            // Assert.
            using var scope = new AssertionScope();
            original.StatusCode.Should().Be(HttpStatusCode.OK);
            other.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Login_WrongPassword_RejectsTheRegisteredUserWithoutIssuingTokens()
        {
            // Arrange.
            await RegisterUserAsync();

            // Act.
            using var login = await LoginAsync("wrong-password");

            // Assert.
            login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            var error = await login.Content.ReadFromJsonAsync<TokenResponse>();
            error.Should().NotBeNull();
            using var scope = new AssertionScope();
            error!.ErrorCode.Should().Be(ResponseErrorCodes.InvalidPassword);
            error.AccessToken.Should().BeNull();
            error.RefreshToken.Should().BeNull();
        }
    }
}
