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
            const string gamesOnly = "?include_games=true&include_dlc=false&include_software=false" +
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
