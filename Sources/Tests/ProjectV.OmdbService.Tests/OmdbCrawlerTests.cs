using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.ContractTests;
using ProjectV.Core.Tests.Helpers.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Communication;
using ProjectV.OmdbService.Tests.Helpers;
using ProjectV.OmdbService.Tests.Helpers.Stubs.Omdb;
using ProjectV.Tests.Searches;
using Xunit;

namespace ProjectV.OmdbService.Tests
{
    [Collection(nameof(ContractServer))]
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

        #region CreateFlow Tests

        [Theory]
        [InlineData(0, true)]
        [InlineData(0, false)]
        [InlineData(2, true)]
        [InlineData(2, false)]
        public async Task CreateFlow_WhenOneSearchStalls_LimitsLaterStarts(int heldIndex, bool matches)
        {
            // Arrange.
            const int window = 32;
            var titles = SimultaneousSearch.CreateTitles(64);
            var held = titles[heldIndex];
            var searches = new HeldSearches(titles) { ReturnMatches = matches };
            using var messages = new MessageHandlerScope(new StubMessageHandler());
            searches.ReleaseAll(except: held);

            // Act.
            using var job = StartJob(searches, titles);
            var started = await searches.StartsBeforeReleaseAsync(held, heldIndex + window);
            var found = await job.GetTitlesAsync();

            // Assert.
            started.Length.Should().Be(heldIndex + window);
            started.Order().Should().Equal(titles.Take(heldIndex + window));
            searches.StartedTitles.Order().Should().Equal(titles);
            found.Should().Equal(matches ? titles : Array.Empty<string>());
        }

        [Fact]
        public async Task CreateFlow_WhenTwoTitlesFindTheSameMovie_KeepsItsFirstPosition()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(5);
            var searches = new HeldSearches(titles);

            // Act.
            using var job = StartJob(searches, titles);
            await searches.WaitForStartsAsync(4);
            searches.Release(titles[2], titles[0]);
            // The fifth search starts only after the third has returned the first movie.
            await searches.WaitForStartsAsync(1);
            searches.ReleaseAll();
            var found = await job.GetTitlesAsync();

            // Assert.
            found.Should().Equal(titles[0], titles[1], titles[3], titles[4]);
        }

        [Fact]
        public async Task CreateFlow_WhenLaterSearchesFinishFirst_KeepsTheOrderOfTheTitles()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(4);
            var searches = new HeldSearches(titles);

            // Act.
            using var job = StartJob(searches, titles);
            await searches.WaitForStartsAsync(titles.Count);
            foreach (string title in titles.Reverse())
            {
                searches.Release(title);
            }

            var found = await job.GetTitlesAsync();

            // Assert.
            found.Should().Equal(titles);
        }

        [Fact]
        public async Task CreateFlow_WithManyTitles_StartsTheFifthSearchOnlyAfterOneEnds()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(6);
            var searches = new HeldSearches(titles);

            // Act.
            using var job = StartJob(searches, titles);
            await searches.WaitForStartsAsync(4);
            bool startedEarly = await searches.StartsAnotherAsync(TimeSpan.FromMilliseconds(250));
            searches.Release(titles[0]);
            await searches.WaitForStartsAsync(1);
            searches.ReleaseAll();
            var found = await job.GetTitlesAsync();

            // Assert.
            startedEarly.Should().BeFalse();
            found.Should().Equal(titles);
        }

        [Fact]
        public async Task CreateFlow_WhenOneOfTheParallelSearchesFails_EndsWithItsError()
        {
            // Arrange.
            var failure = new InvalidOperationException("Provider failed.");
            var titles = SimultaneousSearch.CreateTitles(5);
            var searches = new HeldSearches(titles);

            // Act.
            using var job = StartJob(searches, titles);
            await searches.WaitForStartsAsync(4);
            searches.Fail(titles[0], failure);
            searches.ReleaseAll();
            var collection = () => job.GetTitlesAsync();

            // Assert.
            var error = await collection.Should().ThrowAsync<Exception>();
            error.Which.ToString().Should().Contain(failure.Message);
        }

        #endregion

        #region Helper Methods

        private static CrawlerJob StartJob(HeldSearches searches, IReadOnlyList<string> titles)
        {
            return CrawlerJob.Start(OmdbCrawlerFactory.Create(new StubOmdbClient(searches)), titles);
        }

        #endregion
    }
}
