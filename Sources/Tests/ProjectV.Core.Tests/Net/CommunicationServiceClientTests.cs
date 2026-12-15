using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Newtonsoft.Json.Linq;
using ProjectV.Core.Tests.Helpers.Http;
using ProjectV.Core.Tests.TestCases;
using ProjectV.Tests;
using ProjectV.Tests.Cases;
using Xunit;
using static ProjectV.Core.Tests.Helpers.Http.CommunicationClientFixture;

namespace ProjectV.Core.Tests.Net
{
    [Trait("Category", "Unit")]
    public sealed class CommunicationServiceClientTests
    {
        public CommunicationServiceClientTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_RejectsEachMissingDependency()
        {
            // Arrange.
            using var fixture = new CommunicationClientFixture();
            var factory = fixture.Factory;
            var options = fixture.Options;
            var user = fixture.User;
            var cases = new List<NullArgumentCase>
            {
                new(() => CreateClientWithAllArguments(null!, options, user), "httpClientFactory"),
                new(() => CreateClientWithAllArguments(factory, null!, user), "serviceOptions"),
                new(() => CreateClientWithAllArguments(factory, options, null!), "userServiceOptions"),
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
            string response = Tokens(access, accessExpiry, refresh, refreshExpiry);
            using var fixture = new CommunicationClientFixture(HttpStatusCode.OK, response);
            var login = fixture.Login;

            // Act.
            var result = await fixture.Client.LoginAsync(login);

            // Assert.
            var handler = fixture.Requests;
            handler.Body.Should().NotBeNull();
            var body = JObject.Parse(handler.Body!);
            using var scope = new AssertionScope();
            fixture.Factory.ClientName.Should().Be("login-client");
            handler.Attempts.Should().Be(1);
            handler.Method.Should().Be(HttpMethod.Post);
            handler.RequestUri.Should().Be(new Uri("https://service.test/api/v1/Users/Login"));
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
            string response = ServiceError(code, message);
            using var fixture = new CommunicationClientFixture(HttpStatusCode.Unauthorized, response);

            // Act.
            var result = await fixture.Client.LoginAsync(fixture.Login);

            // Assert.
            using var scope = new AssertionScope();
            fixture.Requests.Attempts.Should().Be(1);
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
            using var fixture = new CommunicationClientFixture(sample.Status, sample.Body, sample.MediaType);

            // Act.
            var result = await fixture.Client.LoginAsync(fixture.Login);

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
            using var fixture = new CommunicationClientFixture();
            var client = fixture.Client;
            var actions = new List<Func<Task>> { () => client.LoginAsync(null!) };

            // Act & Assert.
            foreach (var act in actions)
            {
                await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("login");
            }

            fixture.Requests.Attempts.Should().Be(0);
        }

        #endregion
    }
}
