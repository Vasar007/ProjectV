using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.SteamService.Models;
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

        public SteamContractTests()
        {
        }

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

        public static TheoryData<string, int, double, decimal, int> GameDetails => new()
        {
            { "app-detail-success.json", 16, 19.0, 14.25m, 25 },
            { "app-detail-zero-price.json", 0, 0.0, 0m, 0 },
        };

        [Theory]
        [MemberData(nameof(GameDetails))]
        public async Task TryGetSteamAppAsync_MapsTheRequestedGameAndDiscount(
            string fixture,
            int requiredAge,
            double initialPrice,
            decimal finalPrice,
            int discountPercent
        )
        {
            // Arrange.
            const int gameId = 730;
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath(DetailsPath)
                    .WithParam("appids", gameId.ToString(CultureInfo.InvariantCulture))
                    .WithParam("cc", "US")
                    .WithParam("l", "english"),
                fixture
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
            game.RequiredAge.Should().Be(requiredAge);
            game.PosterPath.Should().Be("https://example.test/header.jpg");
            game.GenreIds.Should().Equal(1, 2);
            game.Price.Should().Be(finalPrice);
            // Steam uses the vote fields for discount percent and original price.
            game.VoteCount.Should().Be(discountPercent);
            game.VoteAverage.Should().Be(initialPrice);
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
