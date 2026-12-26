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

        /// <summary>
        /// Sends a valid request with one replaced list. The value <see langword="null" /> removes the list.
        /// </summary>
        protected Task<HttpResponseMessage> RequestConfigurationAsync(string list, IReadOnlyList<string>? names)
        {
            var requirements = new Dictionary<string, IReadOnlyList<string>>
            {
                ["Input"] = ["LocalFileReaderSimple"],
                ["Services"] = ["Tmdb"],
                ["Appraisals"] = ["TmdbCommon"],
                ["Output"] = ["LocalFileWriter"],
            };
            if (names is null)
            {
                requirements.Remove(list);
            }
            else
            {
                requirements[list] = names;
            }

            return Client.PostAsJsonAsync(ConfigurationPath, requirements);
        }
    }
}
