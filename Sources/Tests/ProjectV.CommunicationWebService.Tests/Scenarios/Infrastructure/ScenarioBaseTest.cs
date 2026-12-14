using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.Tests.Web;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    public abstract class ScenarioBaseTest : WebApplicationTestBase<Startup>
    {
        protected const string AccountName = "scenario-user";
        protected const string AccountPassword = "sample-password";

        private readonly bool _allowSignup;

        protected ScenarioBaseTest(bool allowSignup)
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

        protected async Task RegisterUserAsync()
        {
            using var response = await CommunicationApi.SignupAsync(Client, AccountName, AccountPassword);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        protected Task<HttpResponseMessage> LoginAsync(string password)
        {
            return CommunicationApi.LoginAsync(Client, AccountName, password);
        }
    }
}
