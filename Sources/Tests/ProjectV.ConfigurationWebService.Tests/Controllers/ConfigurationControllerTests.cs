using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Newtonsoft.Json;
using ProjectV.ConfigurationWebService.Tests.ForTests;
using ProjectV.Models.Configuration;
using ProjectV.Models.WebServices.Responses;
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
            using var response = await RequestConfigurationAsync("Services", services);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var crawlers = (await ReadConfigurationAsync(response)).ShellConfig.CrawlersManager.Crawlers;
            crawlers.Select(crawler => crawler.Name.LocalName).Should().Equal("TmdbCrawler", "OmdbCrawler", "SteamCrawler");
            var attributes = crawlers.SelectMany(crawler => crawler.Attributes());
            attributes.Select(attribute => attribute.Name.LocalName).Should().Equal("TmdbMaxRetryCount");
        }

        [Theory]
        [InlineData("Input")]
        [InlineData("Services")]
        [InlineData("Appraisals")]
        [InlineData("Output")]
        public async Task PostConfiguration_MissingList_ReturnsBadRequestWithItsName(string list)
        {
            // Act.
            using var response = await RequestConfigurationAsync(list, names: null);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            string body = await response.Content.ReadAsStringAsync();
            body.Should().ContainEquivalentOf(list);
        }

        [Theory]
        [InlineData("Input")]
        [InlineData("Services")]
        [InlineData("Appraisals")]
        [InlineData("Output")]
        public async Task PostConfiguration_UnknownName_ReturnsBadRequestWithTheName(string list)
        {
            // Act.
            using var response = await RequestConfigurationAsync(list, ["Imdb"]);

            // Assert.
            var error = await ReadBadRequestAsync(response);
            error.ErrorMessage.Should().Be("The request contains unknown names: 'Imdb'.");
        }

        [Fact]
        public async Task PostConfiguration_NoService_ReturnsBadRequest()
        {
            // Act.
            using var response = await RequestConfigurationAsync("Services", []);

            // Assert.
            var error = await ReadBadRequestAsync(response);
            error.ErrorMessage.Should().Be("The request must contain at least one service.");
        }

        #region Helper Methods

        private static async Task<ErrorResponse> ReadBadRequestAsync(HttpResponseMessage response)
        {
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            error.Should().NotBeNull();
            return error!;
        }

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
