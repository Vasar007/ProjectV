using System;
using System.IO;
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
            provider.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request, 0),
                request => AssertRequest(request, 20),
                request => AssertRequest(request, 40)
            );
            provider.HasDefaultKeyHeader.Should().BeFalse();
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
            var result = await find();
            provider.Server.StatusCodes.Should().Equal(200);
            var game = result.Should().BeOfType<SteamGameInfo>().Which;
            game.ThingId.Should().Be(730);
            provider.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request, 0),
                request => AssertRequest(request, 20),
                request => AssertRequest(request, 0),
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
            await load.Should().ThrowAsync<InvalidDataException>();
            provider.Requests.Should().HaveCount(2);
        }

        [Fact]
        public async Task CatalogClient_DoesNotFollowRedirects()
        {
            // Arrange.
            const string path = "/catalog";
            using var provider = new SteamRedirectFixture(path, location: "/other");
            var client = provider.Client;
            var request = provider.RequestMessage;

            // Act.
            using var response = await client.CatalogClient.SendAsync(request).WaitAsync(ContractServer.Timeout);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            provider.Paths.Should().Equal(path);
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
            AssertRequest(provider.Requests.Should().ContainSingle().Which, 0);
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
            provider.Requests.Should().HaveCount(2);
        }

        #endregion

        #region Helper Methods

        private static void AssertRequest(HttpRequestMessage request, int cursor)
        {
            request.Method.Should().Be(HttpMethod.Get);
            request.Headers.GetValues(KeyHeader).Should().Equal(ApiKey);
            var uri = request.RequestUri!;
            uri.GetLeftPart(UriPartial.Path).Should().Be("https://api.steampowered.com/IStoreService/GetAppList/v1/");
            Uri.UnescapeDataString(uri.Query).Should().Be($"?input_json={{\"last_appid\":{cursor}}}");
        }

        #endregion
    }
}
