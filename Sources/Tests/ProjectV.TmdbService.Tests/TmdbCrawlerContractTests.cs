using System;
using System.Linq;
using System.Threading.Tasks;
using Acolyte.Linq;
using AwesomeAssertions;
using ProjectV.ContractTests;
using ProjectV.Core.Tests.Helpers.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Communication;
using ProjectV.Models.Internal;
using ProjectV.Tests.Searches;
using ProjectV.TmdbService.Tests.Helpers;
using ProjectV.TmdbService.Tests.Helpers.Stubs.Tmdb;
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

        [Fact]
        public async Task GetResponse_FailedConfigurationRequest_ReturnsTheMovieAndTriesAgainInTheNextCrawler()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            using var provider = TmdbCrawlerFixture.WithoutConfiguration(title, "search-movie-success.json");

            // Act.
            var first = await provider.Crawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            await provider.Crawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            bool hasValueAfterFailure = TmdbServiceConfiguration.HasValue;
            provider.AddConfiguration();
            var next = await provider.NextCrawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);

            // Assert.
            provider.Server.StatusCodes.Should().Equal(404, 200, 200, 200, 200);
            provider.Server.Paths.Count(path => path == "/3/configuration").Should().Be(2);
            first.Should().ContainSingle().Which.Title.Should().Be(title);
            hasValueAfterFailure.Should().BeFalse();
            next.Should().ContainSingle().Which.Title.Should().Be(title);
            TmdbServiceConfiguration.Configuration.SecureBaseUrl.Should().Be("https://image.example.test/t/p/");
        }

        [Fact]
        public async Task GetResponse_ConfigurationTimeout_ReturnsTheMovie()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            var timeout = new TaskCanceledException("The request timed out.", new TimeoutException());
            using var configuration = new TmdbConfigurationScope();
            using var crawler = TmdbCrawlerFactory.Create(new StubTmdbClient(timeout));

            // Act.
            var movies = await crawler.GetResponse(title, false).AsEnumerableAsync();

            // Assert.
            movies.Should().ContainSingle().Which.Title.Should().Be(title);
        }

        [Fact]
        public async Task GetResponse_StalledConfiguration_SearchesBothTitlesWithoutTheImages()
        {
            // Arrange.
            using var configuration = new TmdbConfigurationScope();
            var pending = new TaskCompletionSource<TmdbServiceConfigurationInfo>();
            var client = new StubTmdbClient { FirstConfiguration = pending.Task };
            using var crawler = TmdbCrawlerFactory.Create(client);

            // Act.
            var first = await crawler.GetResponse("First", false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            var next = await crawler.GetResponse("Next", false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);

            // Assert.
            first.Should().ContainSingle().Which.Title.Should().Be("First");
            next.Should().ContainSingle().Which.Title.Should().Be("Next");
            client.ConfigurationRequests.Should().Be(1);
            TmdbServiceConfiguration.HasValue.Should().BeFalse();
        }

        [Fact]
        public async Task GetResponse_CanceledConfigurationRequest_PropagatesCancellation()
        {
            // Arrange.
            using var configuration = new TmdbConfigurationScope();
            using var crawler = TmdbCrawlerFactory.Create(new StubTmdbClient(new TaskCanceledException()));

            // Act.
            var search = () => crawler.GetResponse("Synthetic Movie", false).AsEnumerableAsync();

            // Assert.
            await search.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task GetResponse_AfterSharedConfigurationIsCanceled_RetriesOnTheSameCrawler()
        {
            // Arrange.
            const string title = "Synthetic Movie";
            var pending = new TaskCompletionSource<TmdbServiceConfigurationInfo>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            var client = new StubTmdbClient { FirstConfiguration = pending.Task };
            using var configuration = new TmdbConfigurationScope();
            using var crawler = TmdbCrawlerFactory.Create(client);

            // Act.
            var first = crawler.GetResponse(title, false).AsEnumerableAsync();
            var second = crawler.GetResponse(title, false).AsEnumerableAsync();
            pending.SetCanceled();

            // Assert.
            var waitForFirst = () => first.WaitAsync(ContractServer.Timeout);
            var waitForSecond = () => second.WaitAsync(ContractServer.Timeout);
            await waitForFirst.Should().ThrowAsync<OperationCanceledException>();
            await waitForSecond.Should().ThrowAsync<OperationCanceledException>();
            client.ConfigurationRequests.Should().Be(1);

            var movies = await crawler.GetResponse(title, false).AsEnumerableAsync().WaitAsync(ContractServer.Timeout);
            movies.Should().ContainSingle().Which.Title.Should().Be(title);
            client.ConfigurationRequests.Should().Be(2);
            TmdbServiceConfiguration.HasValue.Should().BeTrue();
        }

        [Fact]
        public async Task GetResponse_SimultaneousFirstSearches_LoadTheConfigurationOnce()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(1);
            var client = new StubTmdbClient(configurationDelay: TimeSpan.FromMilliseconds(100));
            using var configuration = new TmdbConfigurationScope();
            using var crawler = TmdbCrawlerFactory.Create(client);

            // Act.
            var found = await SimultaneousSearch.FindTitlesAsync(crawler, titles);

            // Assert.
            client.ConfigurationRequests.Should().Be(1);
            found.Should().Equal(titles);
        }

        [Fact]
        public async Task GetResponse_SimultaneousSearches_ReturnEachMovieOnce()
        {
            // Arrange.
            var titles = SimultaneousSearch.CreateTitles(5000);
            using var configuration = new TmdbConfigurationScope();
            using var crawler = TmdbCrawlerFactory.Create(new StubTmdbClient());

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
            using var configuration = new TmdbConfigurationScope();
            searches.ReleaseAll(except: held);

            // Act.
            using var job = CrawlerJob.Start(TmdbCrawlerFactory.Create(new StubTmdbClient(searches: searches)), titles);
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
            using var configuration = new TmdbConfigurationScope();
            var crawler = TmdbCrawlerFactory.Create(new StubTmdbClient(searches: searches));

            // Act.
            using var job = CrawlerJob.Start(crawler, titles);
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
            using var configuration = new TmdbConfigurationScope();
            var crawler = TmdbCrawlerFactory.Create(new StubTmdbClient(searches: searches));

            // Act.
            using var job = CrawlerJob.Start(crawler, titles);
            await searches.WaitForStartsAsync(titles.Count);
            foreach (string title in titles.Reverse())
            {
                searches.Release(title);
            }

            var found = await job.GetTitlesAsync();

            // Assert.
            found.Should().Equal(titles);
        }

        #endregion
    }
}
