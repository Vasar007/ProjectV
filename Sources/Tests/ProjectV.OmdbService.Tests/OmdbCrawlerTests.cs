using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.OmdbService.Tests.Helpers;
using ProjectV.OmdbService.Tests.Helpers.Stubs.Omdb;
using ProjectV.Tests.Searches;
using Xunit;

namespace ProjectV.OmdbService.Tests
{
    [Trait("Category", "Unit")]
    public sealed class OmdbCrawlerTests
    {
        public OmdbCrawlerTests()
        {
        }

        #region GetResponse Tests

        [Fact]
        public async Task GetResponse_SimultaneousSearches_ReturnEachMovieOnce()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(5000);
            using var crawler = OmdbCrawlerFactory.Create(new StubOmdbClient());

            // Act.
            var found = await SimultaneousSearch.FindTitlesAsync(crawler, titles);

            // Assert.
            found.Should().Equal(titles);
        }

        #endregion
    }
}
