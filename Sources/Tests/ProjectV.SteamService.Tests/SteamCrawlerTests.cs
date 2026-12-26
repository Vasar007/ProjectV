using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.Crawlers.Game.Steam;
using ProjectV.SteamService.Storages;
using ProjectV.SteamService.Tests.Helpers.Stubs.Steam;
using ProjectV.Tests.Searches;
using Xunit;

namespace ProjectV.SteamService.Tests
{
    [Trait("Category", "Unit")]
    public sealed class SteamCrawlerTests
    {
        public SteamCrawlerTests()
        {
        }

        #region GetResponse Tests

        [Fact]
        public async Task GetResponse_SimultaneousSearches_RequestOneGameAtATime()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(20);
            using var client = new StubSteamApiClient(titles);
            using var crawler = new SteamCrawler(client, new SteamCatalog(new SteamAppsStorage(), TimeProvider.System));

            // Act.
            var found = await SimultaneousSearch.FindTitlesAsync(crawler, titles);

            // Assert.
            found.Should().Equal(titles);
            client.Overlaps.Should().Be(0);
        }

        #endregion
    }
}
