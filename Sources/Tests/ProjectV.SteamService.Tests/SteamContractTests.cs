using System;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Newtonsoft.Json;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Tests.Helpers;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;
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

        [Fact]
        public void CreateClient_WithDefaultTransports_AcceptsTheCatalogKey()
        {
            // Arrange.
            const string apiKey = CatalogResponse.ApiKey;

            // Act.
            using var client = SteamApiClientFactory.CreateClient(apiKey);

            // Assert.
            client.ApiKey.Should().Be(apiKey);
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
                app => AssertApp(app, 440, "Synthetic Game Gamma"),
                app => AssertApp(app, 570, "Synthetic Game Beta"),
                app => AssertApp(app, 730, "Synthetic Game Alpha")
            );
        }

        #endregion

        #region TryGetSteamAppAsync Tests

        [Theory]
        [ClassData(typeof(SteamPriceCases))]
        public async Task TryGetSteamAppAsync_PaidGame_PreservesCents(TestCase<SteamPrice> testCase)
        {
            // Arrange.
            var price = testCase.Value;
            using var provider = SteamDetailsFixture.WithPrice(GameId, price.Cents);
            const SteamResponseLanguage language = SteamResponseLanguage.English;

            // Act.
            var call = await SteamDetailsFixture.InCultureAsync(
                price.Culture,
                () => provider.Client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, language, provider.Token)
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            call.AfterCall.Should().BeSameAs(call.Caller);
            call.Game.Should().NotBeNull();
            call.Game!.Price.Should().Be(price.ExpectedPrice);
            call.Game.VoteAverage.Should().Be((double) price.ExpectedPrice);
            call.Game.VoteCount.Should().Be(0);
        }

        [Theory]
        [ClassData(typeof(MissingSteamDetailCases))]
        public async Task TryGetSteamAppAsync_MissingRequiredDetail_ReturnsNull(TestCase<MissingSteamDetail> testCase)
        {
            // Arrange.
            using var provider = SteamDetailsFixture.WithoutDetail(GameId, testCase.Value);

            // Act.
            var game = await provider.Client.TryGetSteamAppAsync(
                GameId,
                SteamCountryCode.USA,
                SteamResponseLanguage.English,
                provider.Token
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            game.Should().BeNull();
        }

        [Theory]
        [ClassData(typeof(SteamAgeCases))]
        public async Task TryGetSteamAppAsync_AgeAsText_ReturnsTheNumber(TestCase<SteamAge> testCase)
        {
            // Arrange.
            using var provider = SteamDetailsFixture.WithAge(GameId, testCase.Value.Age);

            // Act.
            var game = await provider.Client.TryGetSteamAppAsync(
                GameId, SteamCountryCode.USA, SteamResponseLanguage.English, provider.Token
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            game.Should().NotBeNull();
            game!.RequiredAge.Should().Be(testCase.Value.ExpectedAge);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_AgeWithoutANumber_SkipsTheGame()
        {
            // Arrange.
            using var provider = SteamDetailsFixture.WithAge(GameId, "MA 15+");

            // Act.
            var game = await provider.Client.TryGetSteamAppAsync(
                GameId, SteamCountryCode.USA, SteamResponseLanguage.English, provider.Token
            );

            // Assert.
            provider.Server.StatusCodes.Should().Equal(200);
            game.Should().BeNull();
        }

        [Fact]
        public async Task TryGetSteamAppAsync_NumberInPlaceOfGenres_ReportsFailure()
        {
            // Arrange.
            using var provider = SteamDetailsFixture.WithInvalidGenres(GameId);

            // Act.
            var getGame = () => provider.Client.TryGetSteamAppAsync(
                GameId, SteamCountryCode.USA, SteamResponseLanguage.English, provider.Token
            );

            // Assert.
            await getGame.Should().ThrowAsync<JsonSerializationException>();
            provider.Server.StatusCodes.Should().Equal(200);
        }

        [Theory]
        [ClassData(typeof(InvalidStoreReplyCases))]
        public async Task TryGetSteamAppAsync_InvalidStoreReply_ReportsFailure(
            TestCase<InvalidStoreReply> testCase
        )
        {
            // Arrange.
            using var provider = SteamDetailsFixture.WithInvalidReply(GameId, testCase.Value.Body);

            // Act.
            var getGame = () => provider.Client.TryGetSteamAppAsync(
                GameId, SteamCountryCode.USA, SteamResponseLanguage.English, provider.Token
            );

            // Assert.
            await getGame.Should().ThrowAsync<System.Text.Json.JsonException>();
            provider.Server.StatusCodes.Should().Equal(200);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_ServiceUnavailable_ReportsFailure()
        {
            // Arrange.
            const SteamResponseLanguage language = SteamResponseLanguage.English;
            using var provider = SteamDetailsFixture.WithUnavailableStore(GameId, language);

            // Act.
            var getGame = () => provider.Client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, language);

            // Assert.
            await getGame.Should().ThrowAsync<HttpRequestException>();
            provider.Server.StatusCodes.Should().Equal(503);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_ConnectionLost_ReportsFailure()
        {
            // Arrange.
            var error = new HttpRequestException("Connection lost.");
            using var client = SteamTestClient.WithStoreFailure(error);

            // Act.
            var getGame = () => client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, SteamResponseLanguage.English);

            // Assert.
            var failure = await getGame.Should().ThrowAsync<HttpRequestException>();
            failure.Which.Should().BeSameAs(error);
        }

        [Fact]
        public async Task TryGetSteamAppAsync_StoreTimeoutWithoutCallerCancellation_ReportsFailure()
        {
            // Arrange.
            var error = new TaskCanceledException("Store timeout.", new TimeoutException());
            using var client = SteamTestClient.WithStoreFailure(error);

            // Act.
            var getGame = () => client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, SteamResponseLanguage.English);

            // Assert.
            await getGame.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task TryGetSteamAppAsync_CanceledByCaller_PropagatesCancellation()
        {
            // Arrange.
            var sample = SteamGameDetailsCases.PaidGame;
            using var provider = new SteamDetailsFixture(GameId, sample.Fixture, sample.Language);
            var token = new CancellationToken(canceled: true);

            // Act.
            var getGame = () => provider.Client.TryGetSteamAppAsync(GameId, SteamCountryCode.USA, sample.Language, token);

            // Assert.
            await getGame.Should().ThrowAsync<OperationCanceledException>();
            provider.Server.StatusCodes.Should().BeEmpty();
        }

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
