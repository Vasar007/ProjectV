using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using Newtonsoft.Json;
using ProjectV.ConfigurationWebService.Tests.ForTests;
using ProjectV.Models.Configuration;
using Xunit;

namespace ProjectV.ConfigurationWebService.Tests.Controllers
{
    public sealed class ConfigurationControllerTests : ConfigurationApiBaseTest
    {
        public ConfigurationControllerTests()
        {
        }

        [Fact]
        public async Task PostConfiguration_KnownServices_ReturnsTheCrawlersWithoutKeys()
        {
            // Arrange.
            string[] services = ["Tmdb", "Omdb", "Steam"];

            // Act.
            using var response = await RequestConfigurationAsync(services);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var crawlers = (await ReadConfigurationAsync(response)).ShellConfig.CrawlersManager.Crawlers;
            crawlers.Select(crawler => crawler.Name.LocalName).Should().Equal("TmdbCrawler", "OmdbCrawler", "SteamCrawler");
            var attributes = crawlers.SelectMany(crawler => crawler.Attributes());
            attributes.Select(attribute => attribute.Name.LocalName).Should().Equal("TmdbMaxRetryCount");
        }

        #region Helper Methods

        private static async Task<ConfigurationXml> ReadConfigurationAsync(HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync();
            var configuration = JsonConvert.DeserializeObject<ConfigurationXml>(body);
            configuration.Should().NotBeNull();
            return configuration!;
        }

        #endregion
    }
}
