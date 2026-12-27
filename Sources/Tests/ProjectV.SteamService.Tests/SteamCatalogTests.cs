using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.SteamService.Tests.Helpers;
using ProjectV.SteamService.Tests.TestCases;
using ProjectV.Tests.Cases;
using SteamWebApiLib.Exceptions;
using Xunit;
using static ProjectV.SteamService.Tests.Helpers.Stubs.Http.CatalogResponse;

namespace ProjectV.SteamService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class SteamCatalogTests
    {
        private const string Target = "Synthetic Game Alpha";

        public SteamCatalogTests()
        {
        }

        #region GetResponse Tests

        [Fact]
        public async Task GetResponse_ColdCache_FindsLastGameAndRequestsItsPrice()
        {
            // Arrange.
            using var provider = new SteamCrawlerFixture([FirstPage, MiddlePage, FinalPage]);

            // Act.
            var result = await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            var game = result.Should().BeOfType<SteamGameInfo>().Which;
            game.ThingId.Should().Be(730);
            game.Title.Should().Be(Target);
            game.Price.Should().Be(14.25m);
            provider.Storage.FindAppIdByName("First").Should().Be(10);
            provider.Storage.FindAppIdByName("Middle").Should().Be(30);
            provider.Storage.FindAppIdByName("Shared").Should().Be(20);
            provider.Storage.FindAppIdByName(Target).Should().Be(game.ThingId);
            provider.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request),
                request => AssertRequest(request, 20),
                request => AssertRequest(request, 40)
            );
        }

        [Fact]
        public async Task GetResponse_FailedMiddlePage_RetriesFromTheStartWithAnEmptyCache()
        {
            // Arrange.
            using var provider = new SteamCrawlerFixture(
                [FirstPage, FailureWithKey(HttpStatusCode.ServiceUnavailable), FirstPage, FinalPage]
            );

            // Act.
            var find = () => provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();

            // Assert.
            var failure = await find.Should().ThrowAsync<HttpRequestException>();
            failure.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
            failure.Which.ToString().Should().NotContain(ApiKey);
            provider.Storage.IsEmpty.Should().BeTrue();
            provider.Server.StatusCodes.Should().BeEmpty();
            provider.Requests.Should().HaveCount(2);
            var result = await find();
            provider.Server.StatusCodes.Should().Equal(200);
            var game = result.Should().BeOfType<SteamGameInfo>().Which;
            game.ThingId.Should().Be(730);
            provider.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request),
                request => AssertRequest(request, 20),
                request => AssertRequest(request),
                request => AssertRequest(request, 20)
            );
        }

        [Fact]
        public async Task GetResponse_CatalogOlderThanOneDay_FindsAGameAddedLater()
        {
            // Arrange.
            const string oldName = "Old Name";
            var oldCatalog = Page(
                "{\"response\":{\"apps\":[{\"appid\":730,\"name\":\"Old Name\"}],\"have_more_results\":false}}"
            );
            using var provider = new SteamCrawlerFixture([oldCatalog], nextResponses: [FinalPage]);
            await provider.Crawler.GetResponse(oldName, outputResults: false).SingleAsync();

            // Act.
            provider.Time.Advance(TimeSpan.FromHours(23));
            await provider.Crawler.GetResponse(oldName, outputResults: false).ToListAsync();
            int requestsOnTheFirstDay = provider.Requests.Count;
            provider.Time.Advance(TimeSpan.FromHours(2));
            var game = await provider.NextCrawler.GetResponse(Target, outputResults: false).SingleAsync();

            // Assert.
            requestsOnTheFirstDay.Should().Be(1);
            game.ThingId.Should().Be(730);
            provider.Requests.Should().ContainSingle();
            provider.NextRequests.Should().ContainSingle();
            provider.Storage.TryGetAppIdByName(oldName).Should().BeNull();
        }

        [Fact]
        public async Task GetResponse_SlowPagedRefresh_ReplacesTheOldCatalog()
        {
            // Arrange.
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var provider = new SteamCrawlerFixture(
                [FinalPage],
                nextResponses: [FirstPage, MiddlePage.HeldUntil(release.Task), FinalPage]
            );
            await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();
            provider.Time.Advance(TimeSpan.FromHours(25));

            // Act.
            var lookup = provider.NextCrawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();
            var timeout = provider.Time.PendingTimeout;
            provider.Time.Advance(TimeSpan.FromSeconds(29));
            release.SetResult();
            var game = await lookup.WaitAsync(ContractServer.Timeout);

            // Assert.
            timeout.Should().Be(TimeSpan.FromSeconds(30));
            game.ThingId.Should().Be(730);
            provider.NextRequests.Should().HaveCount(3);
            provider.Storage.FindAppIdByName("Middle").Should().Be(30);
        }

        [Fact]
        public async Task GetResponse_FailedRefresh_KeepsTheOldCatalogAndWaitsBeforeTheNextTry()
        {
            // Arrange.
            using var provider = new SteamCrawlerFixture(
                [FinalPage, FailureWithKey(HttpStatusCode.ServiceUnavailable), FinalPage]
            );
            await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();
            provider.Time.Advance(TimeSpan.FromHours(25));

            // Act.
            await provider.Crawler.GetResponse(Target, outputResults: false).ToListAsync();
            await provider.Crawler.GetResponse(Target, outputResults: false).ToListAsync();
            int requestsAfterFailure = provider.Requests.Count;
            provider.Time.Advance(TimeSpan.FromMinutes(11));
            await provider.Crawler.GetResponse(Target, outputResults: false).ToListAsync();

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200, 200, 200, 200);
            requestsAfterFailure.Should().Be(2);
            provider.Requests.Should().HaveCount(3);
            provider.Storage.FindAppIdByName(Target).Should().Be(730);
        }

        [Fact]
        public async Task GetResponse_EmptyRefresh_KeepsTheOldCatalogAndWaitsBeforeTheNextTry()
        {
            // Arrange.
            var emptyCatalog = Page("{\"response\":{\"apps\":[],\"have_more_results\":false}}");
            using var provider = new SteamCrawlerFixture([FinalPage, emptyCatalog]);
            await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();
            provider.Time.Advance(TimeSpan.FromHours(25));

            // Act.
            await provider.Crawler.GetResponse(Target, outputResults: false).ToListAsync();
            await provider.Crawler.GetResponse(Target, outputResults: false).ToListAsync();

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200, 200, 200);
            provider.Requests.Should().HaveCount(2);
            provider.Storage.FindAppIdByName(Target).Should().Be(730);
        }

        [Fact]
        public async Task GetResponse_BlankNameBesideAValidGame_StillFindsTheGame()
        {
            // Arrange.
            var page = Page("""
                {"response":{"apps":[{"appid":30,"name":"   "},{"appid":730,"name":"Synthetic Game Alpha"}],
                 "have_more_results":false}}
                """);
            using var provider = new SteamCrawlerFixture([page]);

            // Act.
            var game = await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();

            // Assert.
            game.ThingId.Should().Be(730);
            provider.Storage.FindAppIdByName(Target).Should().Be(730);
            provider.Server.StatusCodes.Should().Equal(200);
        }

        [Fact]
        public async Task GetResponse_RefreshWithOnlyBlankNames_KeepsTheLastUsableCatalog()
        {
            // Arrange.
            var blank = Page("""{"response":{"apps":[{"appid":30,"name":"   "}],"have_more_results":false}}""");
            using var provider = new SteamCrawlerFixture([FinalPage], nextResponses: [blank]);
            await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();
            provider.Time.Advance(TimeSpan.FromHours(25));

            // Act.
            var search = provider.NextCrawler.GetResponse(Target, outputResults: false).ToListAsync().AsTask();
            var error = await Record.ExceptionAsync(() => search);

            // Assert.
            provider.Storage.FindAppIdByName(Target).Should().Be(730);
            error.Should().BeNull();
            (await search).Should().ContainSingle().Which.ThingId.Should().Be(730);
            provider.NextRequests.Should().ContainSingle();
            provider.Server.StatusCodes.Should().Equal(200, 200);
        }

        [Fact]
        public async Task GetResponse_SimultaneousJobs_LoadTheCatalogOnce()
        {
            // Arrange.
            var release = new TaskCompletionSource();
            using var provider = new SteamCrawlerFixture([FinalPage.HeldUntil(release.Task)], nextResponses: [FinalPage]);

            // Act.
            var first = provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();
            var next = provider.NextCrawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();
            release.SetResult();
            var games = await Task.WhenAll(first, next).WaitAsync(ContractServer.Timeout);

            // Assert.
            games.Select(game => game.ThingId).Should().Equal(730, 730);
            provider.Requests.Should().ContainSingle();
            provider.NextRequests.Should().BeEmpty();
        }

        [Fact]
        public async Task GetResponse_FailedFirstLoad_FailsBothWaitersAndLetsANewSearchRetry()
        {
            // Arrange.
            var release = new TaskCompletionSource();
            var failure = FailureWithKey(HttpStatusCode.ServiceUnavailable).HeldUntil(release.Task);
            using var provider = new SteamCrawlerFixture([failure], nextResponses: [FinalPage]);

            // Act.
            var first = provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();
            var next = provider.NextCrawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();
            release.SetResult();

            // Assert.
            foreach (var lookup in new[] { first, next })
            {
                var fail = () => lookup.WaitAsync(ContractServer.Timeout);
                var failureResult = await fail.Should().ThrowAsync<HttpRequestException>();
                failureResult.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
            }
            provider.NextRequests.Should().BeEmpty();
            var game = await provider.NextCrawler.GetResponse(Target, outputResults: false).SingleAsync();
            game.ThingId.Should().Be(730);
            provider.Requests.Should().ContainSingle();
            provider.NextRequests.Should().ContainSingle();
        }

        [Fact]
        public async Task GetResponse_StalledRefresh_StillReturnsTheCachedGame()
        {
            // Arrange.
            var release = new TaskCompletionSource();
            using var provider = new SteamCrawlerFixture([FinalPage], nextResponses: [FinalPage.HeldUntil(release.Task)]);
            await provider.Crawler.GetResponse(Target, outputResults: false).SingleAsync();
            provider.Time.Advance(TimeSpan.FromHours(25));

            // Act.
            try
            {
                var lookup = provider.NextCrawler.GetResponse(Target, outputResults: false).SingleAsync().AsTask();
                var timeout = provider.Time.PendingTimeout;
                provider.Time.Advance(TimeSpan.FromSeconds(30));
                var game = await lookup.WaitAsync(ContractServer.Timeout);

                // Assert.
                timeout.Should().Be(TimeSpan.FromSeconds(30));
                game.ThingId.Should().Be(730);
                provider.NextRequests.Should().ContainSingle();
                provider.Server.StatusCodes.Should().Equal(200, 200);
            }
            finally
            {
                release.TrySetResult();
            }
        }

        #endregion

        #region GetAppListAsync Tests

        [Theory]
        [ClassData(typeof(InvalidCatalogPageCases))]
        public async Task GetAppListAsync_InvalidSecondPage_RejectsTheCatalog(TestCase<string> testCase)
        {
            // Arrange.
            using var provider = new SteamCatalogFixture([FirstPage, Page(testCase.Value)]);

            // Act.
            var load = () => provider.Client.GetAppListAsync();

            // Assert.
            await load.Should().ThrowAsync<SteamApiBadRequestException>();
            provider.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request),
                request => AssertRequest(request, 20)
            );
        }

        [Fact]
        public async Task GetAppListAsync_RejectsARedirectResponse()
        {
            // Arrange.
            using var provider = new SteamCatalogFixture([Redirect("https://redirect.example.test/")]);

            // Act.
            var load = () => provider.Client.GetAppListAsync();

            // Assert.
            var failure = await load.Should().ThrowAsync<HttpRequestException>();
            failure.Which.StatusCode.Should().Be(HttpStatusCode.Redirect);
            failure.Which.ToString().Should().NotContain(ApiKey);
            AssertRequest(provider.Requests.Should().ContainSingle().Which);
        }

        [Fact]
        public async Task GetAppListAsync_CanceledDuringSecondPage_CancelsTheRequest()
        {
            // Arrange.
            using var provider = new SteamCatalogFixture([FirstPage, CancelRequest]);

            // Act.
            var load = () => provider.Client.GetAppListAsync(provider.Token);

            // Assert.
            await load.Should().ThrowAsync<OperationCanceledException>();
            provider.RequestCanceled.Should().BeTrue();
            provider.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request),
                request => AssertRequest(request, 20)
            );
        }

        #endregion

        #region Helper Methods

        private static void AssertRequest(HttpRequestMessage request, int? cursor = null)
        {
            const string gamesOnly = "?max_results=50000&include_games=true&include_dlc=false&include_software=false" +
                                     "&include_videos=false&include_hardware=false";
            request.Method.Should().Be(HttpMethod.Get);
            request.Headers.GetValues(KeyHeader).Should().Equal(ApiKey);
            var uri = request.RequestUri!;
            uri.GetLeftPart(UriPartial.Path).Should().Be("https://api.steampowered.com/IStoreService/GetAppList/v1/");
            uri.Query.Should().Be(cursor is null ? gamesOnly : $"{gamesOnly}&last_appid={cursor}");
        }

        #endregion
    }
}
