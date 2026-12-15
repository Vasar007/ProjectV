using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;
using ProjectV.SteamService.Tests.TestCases;
using ProjectV.Tests.Cases;
using WireMock.RequestBuilders;
using Xunit;

namespace ProjectV.SteamService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class SteamContractTests
    {
        private const string DetailsPath = "/api/appdetails";

        public SteamContractTests()
        {
        }

        [Fact]
        public async Task GetAppListAsync_MapsEachAppIdToItsName()
        {
            // Arrange.
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "app-list-success.json");
            string body = await File.ReadAllTextAsync(path);
            var handler = new StubSteamCatalogHandler((_, _) => StubSteamCatalogHandler.Page(body));
            using var transport = new HttpClient(handler);
            using var client = new SteamApiClient("test-key", transport);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var apps = await client.GetAppListAsync(timeout.Token);

            // Assert.
            handler.Requests.Should().ContainSingle();
            apps.Results.Should().SatisfyRespectively(
                app => AssertApp(app, 730, "Synthetic Game Alpha"),
                app => AssertApp(app, 570, "Synthetic Game Beta"),
                app => AssertApp(app, 440, "Synthetic Game Gamma")
            );
        }

        [Theory]
        [ClassData(typeof(SteamGameDetailsCases))]
        public async Task TryGetSteamAppAsync_MapsTheRequestedGameAndDiscount(TestCase<SteamGameDetails> testCase)
        {
            // Arrange.
            var expected = testCase.Value;
            const int gameId = 730;
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath(DetailsPath)
                    .WithParam("appids", gameId.ToString(CultureInfo.InvariantCulture))
                    .WithParam("cc", "US")
                    .WithParam("l", "english"),
                expected.Fixture
            );
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await client.TryGetSteamAppAsync(
                gameId,
                SteamCountryCode.USA,
                SteamResponseLanguage.English,
                timeout.Token
            );

            // Assert.
            server.AssertSingleMatch();
            game.Should().NotBeNull();
            using var scope = new AssertionScope();
            game!.ThingId.Should().Be(gameId);
            game.Title.Should().Be("Synthetic Game Alpha");
            game.RequiredAge.Should().Be(expected.RequiredAge);
            game.PosterPath.Should().Be("https://example.test/header.jpg");
            game.GenreIds.Should().Equal(1, 2);
            game.Price.Should().Be(expected.FinalPrice);
            // Steam uses the vote fields for discount percent and original price.
            game.VoteCount.Should().Be(expected.DiscountPercent);
            game.VoteAverage.Should().Be(expected.InitialPrice);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_UnsuccessfulResponseReturnsNull()
        {
            // Arrange.
            const int missingId = 999;
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath(DetailsPath)
                    .WithParam("appids", missingId.ToString(CultureInfo.InvariantCulture)),
                "app-detail-not-found.json"
            );
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await client.TryGetSteamAppAsync(
                missingId,
                SteamCountryCode.USA,
                SteamResponseLanguage.English,
                timeout.Token
            );

            // Assert.
            server.AssertSingleMatch();
            game.Should().BeNull();
        }

        #region Helper Methods

        private static void AssertApp(SteamBriefInfo app, int expectedId, string expectedName)
        {
            app.AppId.Should().Be(expectedId);
            app.Name.Should().Be(expectedName);
        }

        private static SteamApiClient CreateClient(ContractServer server)
        {
            string authority = server.Address.GetLeftPart(UriPartial.Authority);
            return new SteamApiClient(new SteamWebApiLib.SteamApiConfig
            {
                ApiKey = "test-key",
                SteamPoweredBaseUrl = authority,
                SteamStoreBaseUrl = authority,
                RetryAttempts = 0,
            });
        }

        #endregion
    }
}
