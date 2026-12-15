using System;
using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers.Appraisals;
using ProjectV.Appraisers.Appraisals.Game.Steam;
using ProjectV.Appraisers.Appraisals.Movie.Omdb;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Appraisers.Tests.Helpers;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using Xunit;
using static ProjectV.Appraisers.Tests.TestCases.NormalizationSamples;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class ProviderAppraisalTests
    {
        private const double TmdbPopularity = 13;
        private const int OmdbVotes = 50;
        private const double OmdbAverage = 5;
        private const int OmdbMetascore = 70;
        private const int DiscountPercent = 25;
        private const double InitialPrice = 13.00;
        private const decimal FinalPrice = 9.75m;

        public ProviderAppraisalTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            const string basicParameter = "basicAppraisal";
            var cases = new List<NullArgumentCase>
            {
                new(() => CreateAppraiserWithAllArguments<TmdbMovieInfo>(appraisal: null!), "appraisal"),
                new(() => new TmdbNormalizedAppraisal(basicAppraisal: null!), basicParameter),
                new(() => new OmdbNormalizedAppraisal(basicAppraisal: null!), basicParameter),
                new(() => new SteamNormalizedAppraisal(basicAppraisal: null!), basicParameter),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        #endregion

        #region PrepareCalculation Tests

        [Fact]
        public void PrepareCalculation_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            const string parameterName = "rawDataContainer";
            var providers = new UnpreparedAppraisals();
            var cases = new List<NullArgumentCase>
            {
                new(() => providers.Tmdb.PrepareCalculation(rawDataContainer: null!), parameterName),
                new(() => providers.Omdb.PrepareCalculation(rawDataContainer: null!), parameterName),
                new(() => providers.Steam.PrepareCalculation(rawDataContainer: null!), parameterName),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        #endregion

        #region GetRatings Tests

        [Fact]
        public void GetRatings_ConsecutiveTmdbCalls_KeepEachMovieAndItsExactPopularity()
        {
            // Arrange.
            var first = CreateTmdbMovie(votes: 100, average: 8.25, popularity: 12.34);
            var second = CreateTmdbMovie(votes: 65, average: 7.5, popularity: 9.876);
            var appraiser = CreateAppraiserWithAllArguments(new TmdbCommonAppraisal());

            // Act.
            var firstRating = appraiser.GetRatings(first, outputResults: false);
            var secondRating = appraiser.GetRatings(second, outputResults: false);

            // Assert.
            using var scope = new AssertionScope();
            AssertTmdbRating(firstRating, first);
            AssertTmdbRating(secondRating, second);
        }

        [Fact]
        public void GetRatings_OmdbUsesTheVoteAverageInsteadOfTheMetascore()
        {
            // Arrange.
            var movie = CreateOmdbMovie(votes: 240, average: 7.75, metascore: 84);
            var appraiser = CreateAppraiserWithAllArguments(new OmdbCommonAppraisal());

            // Act.
            var rating = appraiser.GetRatings(movie, outputResults: false);

            // Assert.
            rating.RatingValue.Should().Be(movie.VoteAverage);
        }

        [Fact]
        public void GetRatings_SteamSubtractsTheInitialPriceFromTheFinalPrice()
        {
            // Arrange.
            var game = CreateSteamGame(discountPercent: 25, initialPrice: 19.00, finalPrice: 14.25m);
            var appraiser = CreateAppraiserWithAllArguments(new SteamCommonAppraisal());

            // Act.
            var rating = appraiser.GetRatings(game, outputResults: false);

            // Assert.
            rating.RatingValue.Should().Be(-4.75);
        }

        [Fact]
        public void GetRatings_TmdbRejectsAnOmdbMovie()
        {
            // Arrange.
            var appraiser = CreateAppraiserWithAllArguments(new TmdbCommonAppraisal());
            var movie = CreateOmdbMovie(OmdbVotes, OmdbAverage, OmdbMetascore);

            // Act.
            Action rate = () => appraiser.GetRatings(movie, outputResults: false);

            // Assert.
            var error = rate.Should().ThrowExactly<ArgumentException>().Which;
            error.Message.Should().Contain(nameof(OmdbMovieInfo)).And.Contain(nameof(TmdbMovieInfo));
        }

        [Fact]
        public void GetRatings_RequiresProviderRangesEvenWhenTheBaseScoreNeedsNoPreparation()
        {
            // Arrange.
            var providers = new UnpreparedAppraisals();
            var tmdbMovie = CreateTmdbMovie(SampleVotes, SampleAverage, TmdbPopularity);
            var omdbMovie = CreateOmdbMovie(OmdbVotes, OmdbAverage, OmdbMetascore);
            var game = CreateSteamGame(DiscountPercent, InitialPrice, FinalPrice);

            // Act.
            Action rateTmdb = () => providers.TmdbAppraiser.GetRatings(tmdbMovie, outputResults: false);
            Action rateOmdb = () => providers.OmdbAppraiser.GetRatings(omdbMovie, outputResults: false);
            Action rateSteam = () => providers.SteamAppraiser.GetRatings(game, outputResults: false);

            // Assert.
            using var scope = new AssertionScope();
            rateTmdb.Should().ThrowExactly<InvalidOperationException>();
            rateOmdb.Should().ThrowExactly<InvalidOperationException>();
            rateSteam.Should().ThrowExactly<InvalidOperationException>();
        }

        [Fact]
        public void GetRatings_TmdbAddsNormalizedPopularityToTheVoteScore()
        {
            // Arrange.
            var movie = CreateTmdbMovie(SampleVotes, SampleAverage, TmdbPopularity);
            var batch = new[]
            {
                CreateTmdbMovie(MinVotes, MinAverage, popularity: 10),
                movie,
                CreateTmdbMovie(MaxVotes, MaxAverage, popularity: 18),
            };
            var appraiser = CreatePreparedTmdbAppraiser(batch);

            // Act.
            var rating = appraiser.GetRatings(movie, outputResults: false);

            // Assert.
            // Votes contribute 0.25 and 0.5. Popularity contributes 0.375.
            rating.RatingValue.Should().Be(1.125);
        }

        [Fact]
        public void GetRatings_OmdbAddsNormalizedMetascoreToTheVoteScore()
        {
            // Arrange.
            var movie = CreateOmdbMovie(OmdbVotes, OmdbAverage, OmdbMetascore);
            var batch = new[]
            {
                CreateOmdbMovie(MinVotes, MinAverage, metascore: 20),
                movie,
                CreateOmdbMovie(MaxVotes, MaxAverage, metascore: 100),
            };
            var appraiser = CreatePreparedOmdbAppraiser(batch);

            // Act.
            var rating = appraiser.GetRatings(movie, outputResults: false);

            // Assert.
            // Votes contribute 0.5 and 0.25. Metascore contributes 0.625.
            rating.RatingValue.Should().Be(1.375);
        }

        [Fact]
        public void GetRatings_SteamIncludesTheNormalizedFinalPrice()
        {
            // Arrange.
            var game = CreateSteamGame(DiscountPercent, InitialPrice, FinalPrice);
            var batch = new[]
            {
                CreateSteamGame(discountPercent: 0, initialPrice: 8.00, finalPrice: 8.00m),
                game,
                CreateSteamGame(discountPercent: 50, initialPrice: 24.00, finalPrice: 12.00m),
            };
            var appraiser = CreatePreparedSteamAppraiser(batch);

            // Act.
            var rating = appraiser.GetRatings(game, outputResults: false);

            // Assert.
            // Discount, initial price and final price contribute 0.5, 0.3125 and 0.4375.
            rating.RatingValue.Should().Be(1.25);
        }

        #endregion

        #region Helper Methods

        private static Appraiser<T> CreateAppraiserWithAllArguments<T>(IAppraisal<T> appraisal) where T : BasicInfo
        {
            return new Appraiser<T>(appraisal);
        }

        private static Appraiser<TmdbMovieInfo> CreatePreparedTmdbAppraiser(TmdbMovieInfo[] batch)
        {
            return TestAppraisersCreator.CreatePreparedTmdbAppraiser(batch);
        }

        private static Appraiser<OmdbMovieInfo> CreatePreparedOmdbAppraiser(OmdbMovieInfo[] batch)
        {
            return TestAppraisersCreator.CreatePreparedOmdbAppraiser(batch);
        }

        private static Appraiser<SteamGameInfo> CreatePreparedSteamAppraiser(SteamGameInfo[] batch)
        {
            return TestAppraisersCreator.CreatePreparedSteamAppraiser(batch);
        }

        private static TmdbMovieInfo CreateTmdbMovie(int votes, double average, double popularity)
        {
            return AppraisalDataGenerator.Instance.CreateTmdbMovie(votes, average, popularity);
        }

        private static OmdbMovieInfo CreateOmdbMovie(int votes, double average, int metascore)
        {
            return AppraisalDataGenerator.Instance.CreateOmdbMovie(votes, average, metascore);
        }

        private static SteamGameInfo CreateSteamGame(int discountPercent, double initialPrice, decimal finalPrice)
        {
            return AppraisalDataGenerator.Instance.CreateSteamGame(discountPercent, initialPrice, finalPrice);
        }

        private static void AssertTmdbRating(RatingDataContainer rating, TmdbMovieInfo movie)
        {
            rating.RatingValue.Should().Be(movie.Popularity);
            rating.DataHandler.Should().BeSameAs(movie);
            rating.RatingId.Should().Be(Guid.Empty);
        }

        #endregion
    }
}
