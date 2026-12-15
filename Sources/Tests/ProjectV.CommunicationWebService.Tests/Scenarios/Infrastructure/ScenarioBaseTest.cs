using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Responses;
using ProjectV.Tests.Web;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    public abstract class ScenarioBaseTest : WebApplicationTestBase<Startup>
    {
        protected const string AccountName = "scenario-user";
        protected const string AccountPassword = "sample-password";

        private readonly bool _allowSignup;

        protected ScenarioBaseTest(bool allowSignup = true)
        {
            _allowSignup = allowSignup;
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings = { ["UserServiceOptions:AllowSignup"] = _allowSignup.ToString() },
            };
        }

        protected async Task<UserId> RegisterUserAsync(string userName = AccountName)
        {
            using var response = await CommunicationApi.SignupAsync(Client, userName, AccountPassword);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var registration = await response.Content.ReadFromJsonAsync<SignupResponse>();
            registration.Should().NotBeNull();
            return UserId.Wrap(registration!.UserId);
        }

        protected Task<HttpResponseMessage> LoginAsync(string password, string userName = AccountName)
        {
            return CommunicationApi.LoginAsync(Client, userName, password);
        }

        protected void Authorize(string? accessToken)
        {
            Client.DefaultRequestHeaders.Authorization = accessToken is null
                ? null
                : new AuthenticationHeaderValue(CommunicationApi.BearerScheme, accessToken);
        }

        protected async Task<TokenResponse> SignInAsync(string userName = AccountName)
        {
            using var login = await LoginAsync(AccountPassword, userName);
            return await ReadTokensAsync(login);
        }

        protected static async Task<TokenResponse> ReadTokensAsync(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<TokenResponse>();
            result.Should().NotBeNull();
            (result!.AccessToken?.Token).Should().NotBeNullOrWhiteSpace();
            (result.RefreshToken?.Token).Should().NotBeNullOrWhiteSpace();
            return result;
        }
    }
}
