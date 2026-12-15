using System.Globalization;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Tests.Helpers;
using ProjectV.SteamService.Tests.TestCases;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.SteamService.Tests
{
    [Collection(nameof(ContractServer))]
    [Trait("Category", "Contract")]
    public sealed class SteamContractTests
    {
        private const int GameId = 730;

        public SteamContractTests()
        {
        }

        #region GetAppListAsync Tests

        [Fact]
        public async Task GetAppListAsync_MapsEachAppIdToItsName()
        {
            // Arrange.
            using var provider = SteamCatalogFixture.FromFixture("app-list-success.json");

            // Act.
            var apps = await provider.Client.GetAppListAsync(provider.Token);

            // Assert.
            provider.Requests.Should().ContainSingle();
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
            using var provider = new SteamDetailsFixture(GameId, expected.Fixture, expected.Language);

            // Act.
            var call = await SteamDetailsFixture.InCultureAsync(
                expected.Culture,
                () => provider.Client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, expected.Language, provider.Token)
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            call.AfterCall.Should().BeSameAs(call.Caller);
            var game = call.Game;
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
            using var provider = new SteamDetailsFixture(GameId, expected.Fixture, expected.Language);
            var defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
            var getGame = () => provider.Client.TryGetSteamAppAsync(
                GameId,
                SteamCountryCode.USA,
                expected.Language,
                provider.Token
            );

            // Act.
            var calls = await Task.WhenAll(
                SteamDetailsFixture.InCultureAsync("de-DE", getGame),
                SteamDetailsFixture.InCultureAsync("ru-RU", getGame)
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200, 200);
            CultureInfo.DefaultThreadCurrentCulture.Should().BeSameAs(defaultCulture);
            foreach (var call in calls)
            {
                call.AfterCall.Should().BeSameAs(call.Caller);
                call.Game.Should().NotBeNull();
                AssertPrices(call.Game!, expected);
            }
        }

        [Fact]
        public async Task TryGetSteamAppAsync_PaidGameWithoutPriceReturnsNull()
        {
            // Arrange.
            const SteamResponseLanguage language = SteamResponseLanguage.English;
            using var provider = new SteamDetailsFixture(GameId, "app-detail-unavailable.json", language);

            // Act.
            var call = await SteamDetailsFixture.InCultureAsync(
                "de-DE",
                () => provider.Client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, language, provider.Token)
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            call.AfterCall.Should().BeSameAs(call.Caller);
            call.Game.Should().BeNull();
        }

        [Fact]
        public async Task TryGetSteamAppAsync_UnsuccessfulResponseReturnsNull()
        {
            // Arrange.
            const int missingId = 999;
            const SteamResponseLanguage language = SteamResponseLanguage.English;
            using var provider = new SteamDetailsFixture(missingId, "app-detail-not-found.json", language);

            // Act.
            var call = await SteamDetailsFixture.InCultureAsync(
                "ru-RU",
                () => provider.Client.TryGetSteamAppAsync(missingId, SteamCountryCode.USA, language, provider.Token)
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            call.AfterCall.Should().BeSameAs(call.Caller);
            call.Game.Should().BeNull();
        }

        #endregion

        #region Helper Methods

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

        #endregion
    }
}
