using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using ProjectV.Tests.Web;

namespace ProjectV.ConfigurationWebService.Tests.ForTests
{
    public abstract class ConfigurationApiBaseTest : WebApplicationTestBase<Startup>
    {
        private const string ConfigurationPath = "/api/v1/Configuration";

        protected ConfigurationApiBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>();
        }

        protected Task<HttpResponseMessage> RequestConfigurationAsync(IReadOnlyList<string> services)
        {
            var requirements = new
            {
                Input = new[] { "LocalFileReaderSimple" },
                Services = services,
                Appraisals = new[] { "TmdbCommon" },
                Output = new[] { "LocalFileWriter" },
            };
            return Client.PostAsJsonAsync(ConfigurationPath, requirements);
        }
    }
}
