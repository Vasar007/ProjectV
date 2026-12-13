using System;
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

        [Fact]
        public async Task TryGetSteamAppAsync_MapsTheRequestedGameAndDiscount()
        {
            // Arrange.
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/api/appdetails")
                    .WithParam("appids", "730")
                    .WithParam("cc", "US")
                    .WithParam("l", "english"),
                "app-detail-success.json"
            );
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await client.TryGetSteamAppAsync(
                730,
                SteamCountryCode.USA,
                SteamResponseLanguage.English,
                timeout.Token
            );

            // Assert.
            server.AssertSingleMatch();
            game.Should().NotBeNull();
            using var scope = new AssertionScope();
            game!.ThingId.Should().Be(730);
            game.Title.Should().Be("Synthetic Game Alpha");
            game.RequiredAge.Should().Be(16);
            game.PosterPath.Should().Be("https://example.test/header.jpg");
            game.GenreIds.Should().Equal(1, 2);
            game.Price.Should().Be(14.25m);
            // Steam uses the vote fields for discount percent and original price.
            game.VoteCount.Should().Be(25);
            game.VoteAverage.Should().Be(19.0);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_UnsuccessfulResponseReturnsNull()
        {
            // Arrange.
            using var server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/api/appdetails").WithParam("appids", "999"),
                "app-detail-not-found.json"
            );
            using var client = CreateClient(server);
            using var timeout = new CancellationTokenSource(ContractServer.Timeout);

            // Act.
            var game = await client.TryGetSteamAppAsync(
                999,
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
            var field = typeof(SteamApiClient).GetField(
                "_steamApiClient",
                BindingFlags.NonPublic | BindingFlags.Instance
            ) ?? throw new MissingFieldException(nameof(SteamApiClient), "_steamApiClient");

            var client = new SteamApiClient("test-key");
            using var original = (SteamSdk) field.GetValue(client)!;
            var local = new SteamSdk(new SteamWebApiLib.SteamApiConfig
            {
                ApiKey = "test-key",
                SteamPoweredBaseUrl = server.Address.GetLeftPart(UriPartial.Authority),
                SteamStoreBaseUrl = server.Address.GetLeftPart(UriPartial.Authority),
                RetryAttempts = 0,
            });
            field.SetValue(client, local);
            return client;
        }

        #endregion
    }
}
