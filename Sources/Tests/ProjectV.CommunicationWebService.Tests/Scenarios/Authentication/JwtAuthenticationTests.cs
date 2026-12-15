using System.Net;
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
            Authorize(tokens.AccessToken!.Token);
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
            var login = await SignInAsync();
            Authorize(login.AccessToken.Token);
            await using var otherHost = await IndependentGateway.StartAsync(login.AccessToken.Token);

            // Act.
            using var original = await Client.GetAsync(CommunicationApi.RequestsPath);
            using var other = await otherHost.Requests.GetAsync(CommunicationApi.RequestsPath);

            // Assert.
            using var scope = new AssertionScope();
            var originalAuth = original.RequestMessage?.Headers.Authorization;
            var otherAuth = other.RequestMessage?.Headers.Authorization;
            (originalAuth?.Scheme).Should().Be("Bearer");
            (originalAuth?.Parameter == login.AccessToken.Token).Should().BeTrue();
            (otherAuth?.Scheme).Should().Be("Bearer");
            (otherAuth?.Parameter == login.AccessToken.Token).Should().BeTrue();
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
