using System.Net;
using System.Threading.Tasks;
using System.Xml.Linq;
using AwesomeAssertions;
using ProjectV.ProcessingWebService.Tests.ForTests;
using Xunit;

namespace ProjectV.ProcessingWebService.Tests.Controllers
{
    public sealed class ProcessingControllerTests : ProcessingApiBaseTest
    {
        private const string RetryAttribute = "TmdbMaxRetryCount=\"10\"";

        public ProcessingControllerTests()
        {
        }

        [Theory]
        [InlineData("TmdbCrawler", "TmdbApiKey")]
        [InlineData("OmdbCrawler", "OmdbApiKey")]
        [InlineData("SteamCrawler", "SteamApiKey")]
        public async Task PostRequestData_DocumentWithAKey_RunsTheJobAndStoresItWithoutTheKey(string crawlerName, string keyName)
        {
            // Arrange.
            const string key = "synthetic-key";
            var crawler = CreateCrawler(crawlerName, new XAttribute(keyName, key));

            // Act.
            using var response = await StartEmptyJobAsync(crawler);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var job = Jobs.Added.Should().ContainSingle().Which;
            job.Config.Should().Contain(crawlerName).And.Contain(RetryAttribute);
            job.Config.Should().NotContain(key).And.NotContain(keyName);
        }

        [Fact]
        public async Task PostRequestData_DocumentWithoutAKey_RunsTheJobWithTheKeyOfTheService()
        {
            // Arrange.
            var crawler = CreateCrawler("TmdbCrawler");

            // Act.
            using var response = await StartEmptyJobAsync(crawler);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            Jobs.Reads.Should().Be(0);
            var job = Jobs.Added.Should().ContainSingle().Which;
            job.Config.Should().NotContain(LocalTmdbKey);
        }

        #region Helper Methods

        private static XElement CreateCrawler(string name, params XAttribute[] attributes)
        {
            return new XElement(name, new XAttribute("TmdbMaxRetryCount", "10"), attributes);
        }

        #endregion
    }
}
