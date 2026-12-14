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
        private const string UserName = "scenario-user";
        protected const string Password = "sample-password";

        protected ScenarioBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            // Each scenario builds its own user store through the real registration endpoint.
            return new TestWebApplicationFactory<Startup>
            {
                Settings = { ["UserServiceOptions:AllowSignup"] = "true" }
            };
        }

        protected async Task RegisterUserAsync()
        {
            using var response = await CommunicationApi.SignupAsync(Client, UserName, Password);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        protected Task<HttpResponseMessage> LoginAsync(string password)
        {
            return CommunicationApi.LoginAsync(Client, UserName, password);
        }
    }
}
