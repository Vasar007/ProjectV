using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Authentication
{
    public sealed class ExistingUserLoginTests : ExistingUserScenarioBaseTest
    {
        public ExistingUserLoginTests()
        {
        }

        [Fact]
        public async Task Login_SignupDisabled_GrantsAccessToAnExistingUser()
        {
            // Arrange.
            const string newUser = "another-user";
            await AddExistingUserAsync();

            // Act.
            using var signup = await CommunicationApi.SignupAsync(Client, newUser, AccountPassword);
            using var login = await LoginAsync(AccountPassword);

            // Assert.
            signup.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            var rejection = await signup.Content.ReadFromJsonAsync<SignupResponse>();
            (rejection?.ErrorCode).Should().Be(ResponseErrorCodes.SignupDisabled);
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            string? token = tokens?.AccessToken?.Token;
            token.Should().NotBeNullOrWhiteSpace();

            // Act.
            Authorize(token);
            using var response = await Client.GetAsync(CommunicationApi.RequestsPath);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
