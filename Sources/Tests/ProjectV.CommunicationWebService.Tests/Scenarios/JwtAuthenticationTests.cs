using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.WebServices.Responses;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios
{
    [Trait("Category", "Integration")]
    public sealed class JwtAuthenticationTests
    {
        private const string RequestsPath = "/api/v1/Requests";
        private const string LoginPath = "/api/v1/Users/login";
        private const string UserName = "scenario-user";
        private const string Password = "sample-password";
        private const string BearerScheme = "Bearer";

        public JwtAuthenticationTests()
        {
        }

        #region Requests

        [Fact]
        public async Task Requests_WithoutToken_RejectsBothMethodsBeforeReadingTheBody()
        {
            // Arrange.
            await using var factory = CreateFactory();
            using var client = factory.CreateClient();
            using var content = CreateMalformedContent();

            // Act.
            using var get = await client.GetAsync(RequestsPath);
            using var post = await client.PostAsync(RequestsPath, content);

            // Assert.
            using var scope = new AssertionScope();
            get.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            post.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            post.Headers.WwwAuthenticate.Should().Contain(challenge => challenge.Scheme == BearerScheme);
        }

        [Fact]
        public async Task Login_RegisteredUser_IssuesTokensAndGrantsAccessToRequests()
        {
            // Arrange.
            await using var factory = CreateFactory();
            using var client = factory.CreateClient();
            await RegisterUserAsync(client);

            // Act.
            using var login = await LoginAsync(client, Password);

            // Assert.
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            tokens.Should().NotBeNull();
            (tokens!.AccessToken?.Token).Should().NotBeNullOrWhiteSpace();
            (tokens.RefreshToken?.Token).Should().NotBeNullOrWhiteSpace();

            // Act.
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                BearerScheme, tokens.AccessToken!.Token
            );
            using var get = await client.GetAsync(RequestsPath);
            using var content = CreateMalformedContent();
            using var post = await client.PostAsync(RequestsPath, content);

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
            await using var issuer = CreateFactory();
            using var client = issuer.CreateClient();
            await RegisterUserAsync(client);
            using var login = await LoginAsync(client, Password);
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            string? token = tokens?.AccessToken?.Token;
            token.Should().NotBeNullOrWhiteSpace();
            var authorization = new AuthenticationHeaderValue(BearerScheme, token);
            client.DefaultRequestHeaders.Authorization = authorization;
            await using var otherHost = CreateFactory();
            using var otherClient = otherHost.CreateClient();
            otherClient.DefaultRequestHeaders.Authorization = authorization;

            // Act.
            using var original = await client.GetAsync(RequestsPath);
            using var other = await otherClient.GetAsync(RequestsPath);

            // Assert.
            using var scope = new AssertionScope();
            original.StatusCode.Should().Be(HttpStatusCode.OK);
            other.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Login_WrongPassword_RejectsTheRegisteredUserWithoutIssuingTokens()
        {
            // Arrange.
            await using var factory = CreateFactory();
            using var client = factory.CreateClient();
            await RegisterUserAsync(client);

            // Act.
            using var login = await LoginAsync(client, "wrong-password");

            // Assert.
            login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            var error = await login.Content.ReadFromJsonAsync<TokenResponse>();
            error.Should().NotBeNull();
            using var scope = new AssertionScope();
            error!.ErrorCode.Should().Be("L03");
            error.AccessToken.Should().BeNull();
            error.RefreshToken.Should().BeNull();
        }

        #endregion

        #region Helper Methods

        private static TestWebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings = { ["UserServiceOptions:AllowSignup"] = "true" }
            };
        }

        private static async Task RegisterUserAsync(HttpClient client)
        {
            var registration = new
            {
                UserName,
                Password,
                ConfirmPassword = Password,
                Timestamp = DateTime.UtcNow
            };
            using var response = await client.PostAsJsonAsync("/api/v1/Users/signup", registration);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password)
        {
            return client.PostAsJsonAsync(LoginPath, new { UserName, Password = password });
        }

        private static StringContent CreateMalformedContent()
        {
            // The same body reaches model validation only after successful authentication.
            return new StringContent("{", Encoding.UTF8, "application/json");
        }

        #endregion
    }
}
