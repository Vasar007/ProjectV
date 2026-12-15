using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Tests.TestCases;
using ProjectV.Tests.Cases;
using WireMock.RequestBuilders;
using Xunit;
using SteamSdk = SteamWebApiLib.SteamApiClient;

namespace ProjectV.SteamService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class SteamContractTests
    {
        private const string DetailsPath = "/api/appdetails";
        private const int GameId = 730;

        public SteamContractTests()
        {
        }

        #region GetAppListAsync Tests

        [Fact]
        public async Task GetAppListAsync_MapsEachAppIdToItsName()
        {
            // Arrange.
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/ISteamApps/GetAppList/v0002/"),
                "app-list-success.json"
            );
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var apps = await client.GetAppListAsync(timeout.Token);

            // Assert.
            server.AssertSingleMatch();
            apps.Results.Should().SatisfyRespectively(
                app => AssertApp(app, 730, "Synthetic Game Alpha"),
                app => AssertApp(app, 570, "Synthetic Game Beta"),
                app => AssertApp(app, 440, "Synthetic Game Gamma")
            );
        }

        #endregion

        #region TryGetSteamAppAsync Tests

        [Theory]
        [ClassData(typeof(SteamGameDetailsCases))]
        public async Task TryGetSteamAppAsync_MapsTheRequestedGameAndDiscount(TestCase<SteamGameDetails> testCase)
        {
            // Arrange.
            var expected = testCase.Value;
            using var server = StartDetailsServer(GameId, expected.Fixture, expected.Language);
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await GetGameAsync(client, GameId, expected.Culture, timeout.Token, expected.Language);

            // Assert.
            server.AssertSingleMatch();
            game.Should().NotBeNull();
            using var scope = new AssertionScope();
            game!.ThingId.Should().Be(GameId);
            game.Title.Should().Be("Synthetic Game Alpha");
            game.ReleaseDate.Should().Be(expected.ReleaseDate);
            game.RequiredAge.Should().Be(expected.RequiredAge);
            game.PosterPath.Should().Be("https://example.test/header.jpg");
            game.GenreIds.Should().Equal(1, 2);
            AssertPrices(game, expected);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_ConcurrentCallsPreserveCallerCulturesAndPrices()
        {
            // Arrange.
            var expected = SteamGameDetailsCases.PaidGame;
            using var server = StartDetailsServer(GameId, expected.Fixture);
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);
            var defaultCulture = CultureInfo.DefaultThreadCurrentCulture;

            // Act.
            var games = await Task.WhenAll(
                GetGameAsync(client, GameId, "de-DE", timeout.Token),
                GetGameAsync(client, GameId, "ru-RU", timeout.Token)
            );

            // Assert.
            CultureInfo.DefaultThreadCurrentCulture.Should().BeSameAs(defaultCulture);
            foreach (var game in games)
            {
                game.Should().NotBeNull();
                AssertPrices(game!, expected);
            }
        }

        [Fact]
        public async Task TryGetSteamAppAsync_PaidGameWithoutPriceReturnsNull()
        {
            // Arrange.
            using var server = StartDetailsServer(GameId, "app-detail-unavailable.json");
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await GetGameAsync(client, GameId, "de-DE", timeout.Token);

            // Assert.
            server.AssertSingleMatch();
            game.Should().BeNull();
        }

        [Fact]
        public async Task TryGetSteamAppAsync_UnsuccessfulResponseReturnsNull()
        {
            // Arrange.
            const int missingId = 999;
            using var server = StartDetailsServer(missingId, "app-detail-not-found.json");
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await GetGameAsync(client, missingId, "ru-RU", timeout.Token);

            // Assert.
            server.AssertSingleMatch();
            game.Should().BeNull();
        }

        #endregion

        #region Helper Methods

        private static ContractServer StartDetailsServer(
            int appId,
            string fixture,
            SteamResponseLanguage language = SteamResponseLanguage.English
        )
        {
            return ContractServer.Start(
                Request.Create().UsingGet().WithPath(DetailsPath)
                    .WithParam("appids", appId.ToString(CultureInfo.InvariantCulture))
                    .WithParam("cc", "US")
                    .WithParam("l", language.ToString().ToLowerInvariant()),
                fixture
            );
        }

        private static async Task<SteamGameInfo?> GetGameAsync(
            SteamApiClient client,
            int appId,
            string cultureName,
            CancellationToken token,
            SteamResponseLanguage language = SteamResponseLanguage.English
        )
        {
            var previous = CultureInfo.CurrentCulture;
            var caller = CultureInfo.GetCultureInfo(cultureName);
            try
            {
                CultureInfo.CurrentCulture = caller;
                var game = await client.TryGetSteamAppAsync(
                    appId,
                    SteamCountryCode.USA,
                    language,
                    token
                );
                CultureInfo.CurrentCulture.Should().BeSameAs(caller);
                return game;
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        private static void AssertPrices(SteamGameInfo game, SteamGameDetails expected)
        {
            game.Price.Should().Be(expected.FinalPrice);
            // Steam uses the vote fields for discount percent and original price.
            game.VoteCount.Should().Be(expected.DiscountPercent);
            game.VoteAverage.Should().Be(expected.InitialPrice);
        }

        private static void AssertApp(SteamBriefInfo app, int expectedId, string expectedName)
        {
            app.AppId.Should().Be(expectedId);
            app.Name.Should().Be(expectedName);
        }

        private static SteamApiClient CreateClient(ContractServer server)
        {
            // The wrapper creates its own SDK client and exposes no endpoint settings.
            const string clientField = "_steamApiClient";
            const string apiKey = "test-key";
            var field = typeof(SteamApiClient).GetField(
                clientField,
                BindingFlags.NonPublic | BindingFlags.Instance
            ) ?? throw new MissingFieldException(nameof(SteamApiClient), clientField);

            var client = new SteamApiClient(apiKey);
            using var original = (SteamSdk) field.GetValue(client)!;
            string authority = server.Address.GetLeftPart(UriPartial.Authority);
            var local = new SteamSdk(new SteamWebApiLib.SteamApiConfig
            {
                ApiKey = apiKey,
                SteamPoweredBaseUrl = authority,
                SteamStoreBaseUrl = authority,
                RetryAttempts = 0,
            });
            field.SetValue(client, local);
            return client;
        }

        #endregion
    }
}
