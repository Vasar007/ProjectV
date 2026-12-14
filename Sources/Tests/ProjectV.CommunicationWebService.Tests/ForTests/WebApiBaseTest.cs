using Microsoft.AspNetCore.Mvc.Testing;
using ProjectV.Tests.Web;

namespace ProjectV.CommunicationWebService.Tests.ForTests
{
    public abstract class WebApiBaseTest : WebApplicationTestBase<Startup>
    {
        protected WebApiBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings = { ["UserServiceOptions:AllowSignup"] = "false" }
            };
        }
    }
}
