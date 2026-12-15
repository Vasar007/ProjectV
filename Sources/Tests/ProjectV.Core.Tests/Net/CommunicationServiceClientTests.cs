using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Newtonsoft.Json.Linq;
using ProjectV.Configuration.Options;
using ProjectV.Core.Services.Clients;
using ProjectV.Core.Tests.Helpers.Stubs.Http;
using ProjectV.Core.Tests.TestCases;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Tests;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.Core.Tests.Net
{
    [Trait("Category", "Unit")]
    public sealed class CommunicationServiceClientTests
    {
        private const string BaseAddress = "https://service.test";
        private const string LoginPath = "/api/v1/Users/Login";
        private const string ClientName = "login-client";
        private const string UserName = "reader";
        private const string Password = "sample";

        public CommunicationServiceClientTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_RejectsEachMissingDependency()
        {
            // Arrange.
            using var handler = CreateHandler(HttpStatusCode.OK, "{}");
            var factory = CreateFactory(handler);
            var options = CreateServiceOptions();
            var user = new UserServiceOptions();
            var cases = new List<NullArgumentCase>
            {
                new(() => CreateClient(null!, options, user), "httpClientFactory"),
                new(() => CreateClient(factory, null!, user), "serviceOptions"),
                new(() => CreateClient(factory, options, null!), "userServiceOptions"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        #endregion

        #region Login Tests

        [Fact]
        public async Task LoginAsync_PostsTheCredentialsAndReadsBothTokens()
        {
            // Arrange.
            const string access = "sample-access";
            const string refresh = "sample-refresh";
            var now = DateTime.UtcNow;
            var accessExpiry = now.AddHours(1);
            var refreshExpiry = now.AddDays(1);
            string response = new JObject
            {
                ["AccessToken"] = new JObject { ["Token"] = access, ["ExpiryDateUtc"] = accessExpiry },
                ["RefreshToken"] = new JObject { ["Token"] = refresh, ["ExpiryDateUtc"] = refreshExpiry },
            }.ToString();
            using var handler = CreateHandler(HttpStatusCode.OK, response);
            var factory = CreateFactory(handler);
            using var client = CreateClient(factory, CreateServiceOptions(), new UserServiceOptions());
            var login = CreateLogin();

            // Act.
            var result = await client.LoginAsync(login);

            // Assert.
            handler.Body.Should().NotBeNull();
            var body = JObject.Parse(handler.Body!);
            using var scope = new AssertionScope();
            factory.ClientName.Should().Be(ClientName);
            handler.Attempts.Should().Be(1);
            handler.Method.Should().Be(HttpMethod.Post);
            handler.RequestUri.Should().Be(new Uri(BaseAddress + LoginPath));
            body.Value<string>("UserName").Should().Be(UserName);
            body.Value<string>("Password").Should().Be(Password);
            result.IsSuccess.Should().BeTrue();
            (result.Ok?.AccessToken?.Token).Should().Be(access);
            (result.Ok?.AccessToken?.ExpiryDateUtc).Should().Be(accessExpiry);
            (result.Ok?.RefreshToken?.Token).Should().Be(refresh);
            (result.Ok?.RefreshToken?.ExpiryDateUtc).Should().Be(refreshExpiry);
        }

        [Fact]
        public async Task LoginAsync_PreservesTheServiceErrorOnUnauthorized()
        {
            // Arrange.
            const string code = "login-denied";
            const string message = "Unknown user.";
            string response = new JObject { ["ErrorCode"] = code, ["ErrorMessage"] = message }.ToString();
            using var handler = CreateHandler(HttpStatusCode.Unauthorized, response);
            using var client = CreateClient(CreateFactory(handler), CreateServiceOptions(), new UserServiceOptions());

            // Act.
            var result = await client.LoginAsync(CreateLogin());

            // Assert.
            using var scope = new AssertionScope();
            handler.Attempts.Should().Be(1);
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(code);
            (result.Error?.ErrorMessage).Should().Be(message);
        }

        [Theory]
        [ClassData(typeof(HttpErrorCases))]
        public async Task LoginAsync_ReadsErrorsFromOtherResponseFormats(TestCase<HttpError> testCase)
        {
            // Arrange.
            var sample = testCase.Value;
            using var handler = CreateHandler(sample.Status, sample.Body, sample.MediaType);
            using var client = CreateClient(CreateFactory(handler), CreateServiceOptions(), new UserServiceOptions());

            // Act.
            var result = await client.LoginAsync(CreateLogin());

            // Assert.
            using var scope = new AssertionScope();
            result.IsSuccess.Should().BeFalse();
            (result.Error?.ErrorCode).Should().Be(((int) sample.Status).ToString());
            (result.Error?.ErrorMessage).Should().Be(sample.ExpectedMessage);
        }

        [Fact]
        public async Task LoginAsync_RejectsNullBeforeSendingARequest()
        {
            // Arrange.
            using var handler = CreateHandler(HttpStatusCode.OK, "{}");
            using var client = CreateClient(CreateFactory(handler), CreateServiceOptions(), new UserServiceOptions());
            var actions = new List<Func<Task>> { () => client.LoginAsync(null!) };

            // Act & Assert.
            foreach (var act in actions)
            {
                await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("login");
            }

            handler.Attempts.Should().Be(0);
        }

        #endregion

        #region Helper Methods

        private static CommunicationServiceClient CreateClient(
            IHttpClientFactory factory,
            ProjectVServiceOptions options,
            UserServiceOptions user
        )
        {
            return new CommunicationServiceClient(factory, options, user);
        }

        private static ProjectVServiceOptions CreateServiceOptions()
        {
            return new ProjectVServiceOptions
            {
                RestApi = new RestApiOptions
                {
                    CommunicationServiceBaseAddress = BaseAddress,
                    CommunicationServiceLoginApiUrl = LoginPath,
                },
                HttpClient = new HttpClientOptions
                {
                    HttpClientDefaultName = ClientName,
                    ShouldDisposeHttpClient = true,
                },
            };
        }

        private static LoginRequest CreateLogin()
        {
            return new LoginRequest { UserName = UserName, Password = Password };
        }

        private static StubHttpClientFactory CreateFactory(HttpMessageHandler handler)
        {
            return new StubHttpClientFactory(handler);
        }

        private static StubHttpMessageHandler CreateHandler(
            HttpStatusCode status,
            string body,
            string mediaType = "application/json"
        )
        {
            return new StubHttpMessageHandler(_ => new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType),
            });
        }

        #endregion
    }
}
