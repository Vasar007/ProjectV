using System.Linq;
using System.Threading.Tasks;
using Acolyte.Linq;
using AwesomeAssertions;
using ProjectV.ContractTests;
using ProjectV.TmdbService.Tests.Helpers;
using Xunit;

namespace ProjectV.TmdbService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class TmdbCrawlerContractTests
    {
        public TmdbCrawlerContractTests()
        {
        }

        #region GetResponse Tests

        [Fact]
        public async Task GetResponse_ReusesConfigurationAndSearchesEveryTitle()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            const string partialTitle = "Synthetic";
            using var provider = new TmdbCrawlerFixture(title, partialTitle, sharedResponse: "search-movie-success.json");
            var crawler = provider.Crawler;
            var nextCrawler = provider.NextCrawler;

            // Act.
            var first = await crawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            var duplicate = await crawler.GetResponse(partialTitle, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            var next = await nextCrawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200, 200, 200, 200);
            provider.SearchesFor(title).Should().Be(2);
            provider.SearchesFor(partialTitle).Should().Be(1);
            provider.Server.Paths.Count(path => path == "/3/configuration").Should().Be(1);
            TmdbServiceConfiguration.Configuration.SecureBaseUrl.Should().Be("https://image.example.test/t/p/");
            first.Should().ContainSingle().Which.Title.Should().Be(title);
            duplicate.Should().BeEmpty();
            next.Should().ContainSingle().Which.Title.Should().Be(title);
        }

        #endregion
    }
}
