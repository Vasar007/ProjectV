using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Game.Steam;
using ProjectV.Models.Data;
using ProjectV.SteamService.Storages;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;
using ProjectV.SteamService.Tests.TestCases;
using ProjectV.Tests.Cases;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;
using static ProjectV.SteamService.Tests.Helpers.Stubs.Http.StubSteamCatalogHandler;

namespace ProjectV.SteamService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class SteamCatalogTests
    {
        private const string ApiKey = "synthetic-catalog-key";
        private const string KeyHeader = "x-webapi-key";
        private const string Target = "Synthetic Game Alpha";
        private const string FirstPage = "{\"response\":{\"apps\":[{\"appid\":10,\"name\":\"First\"}],\"have_more_results\":true,\"last_appid\":20}}";
        private const string MiddlePage = "{\"response\":{\"apps\":[{\"appid\":30,\"name\":\"Middle\"}],\"have_more_results\":true,\"last_appid\":40}}";
        private const string FinalPage = "{\"response\":{\"apps\":[{\"appid\":730,\"name\":\"Synthetic Game Alpha\"}],\"have_more_results\":false}}";

        public SteamCatalogTests()
        {
        }

        #region GetResponse Tests

        [Fact]
        public async Task GetResponse_ColdCache_FindsLastGameAndRequestsItsPrice()
        {
            // Arrange.
            using var server = StartDetailsServer();
            var handler = new StubSteamCatalogHandler((attempt, _) => attempt switch
            {
                1 => Page(FirstPage),
                2 => Page(MiddlePage),
                3 => Page(FinalPage),
                _ => throw new InvalidOperationException("Unexpected catalog request."),
            });
            using var transport = new HttpClient(handler);
            var storage = new SteamAppsStorage();
            using var crawler = CreateCrawler(server, transport, storage);

            // Act.
            var game = await FindGameAsync(crawler);

            // Assert.
            server.AssertSingleMatch();
            game.ThingId.Should().Be(730);
            game.Title.Should().Be(Target);
            game.Price.Should().Be(14.25m);
            storage.FindAppIdByName("First").Should().Be(10);
            storage.FindAppIdByName("Middle").Should().Be(30);
            handler.Requests.Should().SatisfyRespectively(
                request => AssertRequest(request, 0),
                request => AssertRequest(request, 20),
                request => AssertRequest(request, 40)
            );
            transport.DefaultRequestHeaders.Contains(KeyHeader).Should().BeFalse();
        }

        [Fact]
        public async Task GetResponse_FailedMiddlePage_RetriesFromTheStartWithAnEmptyCache()
        {
            // Arrange.
            using var server = StartDetailsServer();
            var handler = new StubSteamCatalogHandler((attempt, _) => attempt switch
            {
                1 or 3 => Page(FirstPage),
                2 => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    ReasonPhrase = ApiKey,
                    Content = new StringContent(ApiKey),
                },
                4 => Page(FinalPage),
                _ => throw new InvalidOperationException("Unexpected catalog request."),
            });
            using var transport = new HttpClient(handler);
            var storage = new SteamAppsStorage();
            using var crawler = CreateCrawler(server, transport, storage);

            // Act.
            var find = () => FindGameAsync(crawler);

            // Assert.
            var failure = await find.Should().ThrowAsync<HttpRequestException>();
            failure.Which.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
            failure.Which.ToString().Should().NotContain(ApiKey);
            storage.IsEmpty.Should().BeTrue();
            var game = await find();
            server.AssertSingleMatch();
            game.ThingId.Should().Be(730);
            handler.Requests.Should().SatisfyRespectively(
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
            var handler = new StubSteamCatalogHandler((attempt, _) => attempt switch
            {
                1 => Page(FirstPage),
                2 => Page(testCase.Value),
                _ => throw new InvalidOperationException("Unexpected catalog request."),
            });
            using var transport = new HttpClient(handler);
            using var client = new SteamApiClient(ApiKey, transport);

            // Act.
            var load = () => client.GetAppListAsync();

            // Assert.
            await load.Should().ThrowAsync<InvalidDataException>();
            handler.Requests.Should().HaveCount(2);
        }

        [Fact]
        public async Task CatalogClient_DoesNotFollowRedirects()
        {
            // Arrange.
            using var server = WireMockServer.Start("http://127.0.0.1:0");
            server.Given(Request.Create().UsingGet().WithPath("/catalog"))
                .RespondWith(Response.Create().WithStatusCode(302).WithHeader("Location", "/other"));
            using var client = new SteamApiClient(ApiKey);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{server.Url}/catalog");
            request.Headers.Add(KeyHeader, ApiKey);

            // Act.
            using var response = await client.CatalogClient.SendAsync(request).WaitAsync(ContractServer.Timeout);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.Redirect);
            server.LogEntries.Should().ContainSingle().Which.RequestMessage!.Path.Should().Be("/catalog");
        }

        [Fact]
        public async Task GetAppListAsync_RejectsARedirectResponse()
        {
            // Arrange.
            var handler = new StubSteamCatalogHandler((_, _) => new HttpResponseMessage(HttpStatusCode.Redirect)
            {
                Headers = { Location = new Uri("https://redirect.example.test/") },
            });
            using var transport = new HttpClient(handler);
            using var client = new SteamApiClient(ApiKey, transport);

            // Act.
            var load = () => client.GetAppListAsync();

            // Assert.
            var failure = await load.Should().ThrowAsync<HttpRequestException>();
            failure.Which.StatusCode.Should().Be(HttpStatusCode.Redirect);
            AssertRequest(handler.Requests.Should().ContainSingle().Which, 0);
        }

        [Fact]
        public async Task GetAppListAsync_CanceledDuringSecondPage_CancelsTheRequest()
        {
            // Arrange.
            using var cancellation = new CancellationTokenSource();
            var handler = new StubSteamCatalogHandler((attempt, token) =>
            {
                if (attempt == 1) return Page(FirstPage);

                cancellation.Cancel();
                token.IsCancellationRequested.Should().BeTrue();
                token.ThrowIfCancellationRequested();
                return Page(FinalPage);
            });
            using var transport = new HttpClient(handler);
            using var client = new SteamApiClient(ApiKey, transport);

            // Act.
            var load = () => client.GetAppListAsync(cancellation.Token);

            // Assert.
            await load.Should().ThrowAsync<OperationCanceledException>();
            handler.Requests.Should().HaveCount(2);
        }

        #endregion

        #region Helper Methods

        private static ContractServer StartDetailsServer()
        {
            return ContractServer.Start(
                Request.Create().UsingGet().WithPath("/api/appdetails").WithParam("appids", "730")
                    .WithHeader(headers => !headers.Keys.Contains(KeyHeader, StringComparer.OrdinalIgnoreCase))
                    .WithUrl(url => !url.Contains(ApiKey, StringComparison.Ordinal)),
                "app-detail-success.json"
            );
        }

        private static SteamCrawler CreateCrawler(ContractServer server, HttpClient transport, SteamAppsStorage storage)
        {
            string authority = server.Address.GetLeftPart(UriPartial.Authority);
            var config = new SteamWebApiLib.SteamApiConfig
            {
                ApiKey = ApiKey,
                SteamPoweredBaseUrl = authority,
                SteamStoreBaseUrl = authority,
                RetryAttempts = 0,
            };
            return new SteamCrawler(new SteamApiClient(config, transport), storage);
        }

        private static async Task<SteamGameInfo> FindGameAsync(SteamCrawler crawler)
        {
            var result = await crawler.GetResponse(Target, outputResults: false).SingleAsync();
            return result.Should().BeOfType<SteamGameInfo>().Which;
        }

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
