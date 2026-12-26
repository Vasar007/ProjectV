using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using ProjectV.Configuration;
using ProjectV.DataAccessLayer.Services.Jobs;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;
using ProjectV.ProcessingWebService.Tests.Helpers.Stubs.Jobs;
using ProjectV.Tests.Web;

namespace ProjectV.ProcessingWebService.Tests.ForTests
{
    public abstract class ProcessingApiBaseTest : WebApplicationTestBase<Startup>
    {
        private const string ProcessingPath = "/api/v1/Processing";

        protected const string LocalTmdbKey = "local-tmdb-key";

        private protected StubJobInfoService Jobs { get; } = new();

        static ProcessingApiBaseTest()
        {
            // The service reads its keys from this shared element, so the test needs no configuration file.
            ConfigModule.GetConfigForCrawler("Tmdb").SetAttributeValue("TmdbApiKey", LocalTmdbKey);
        }

        protected ProcessingApiBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                ConfigureServices = services => services.AddSingleton<IJobInfoService>(Jobs),
            };
        }

        /// <summary>
        /// Runs a job without titles, so the crawler is created but never calls its provider.
        /// </summary>
        protected async Task<HttpResponseMessage> StartEmptyJobAsync(XElement crawler)
        {
            var configuration = XmlConfigCreator.CreateXmlConfigBasedOnRequirements(
                new ConfigRequirements(input: [], services: [], appraisals: [], output: [])
            );
            configuration.ShellConfig.CrawlersManager.Crawlers = [crawler];
            var job = new StartJobDataResponce
            {
                ThingNames = [],
                ConfigurationXml = configuration,
            };

            using var content = new StringContent(JsonConvert.SerializeObject(job), Encoding.UTF8, "application/json");
            return await Client.PostAsync(ProcessingPath, content);
        }
    }
}
