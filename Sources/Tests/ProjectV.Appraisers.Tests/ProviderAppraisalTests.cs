using System;
using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers.Appraisals;
using ProjectV.Appraisers.Appraisals.Game.Steam;
using ProjectV.Appraisers.Appraisals.Movie.Omdb;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class ProviderAppraisalTests
    {
        private const int MinVotes = 10;
        private const int MaxVotes = 90;
        private const double MinAverage = 4;
        private const double MaxAverage = 8;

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
            var basic = new BasicAppraisalCommon();
            var tmdb = new TmdbNormalizedAppraisal(basic);
            var omdb = new OmdbNormalizedAppraisal(basic);
            var steam = new SteamNormalizedAppraisal(basic);
            var cases = new List<NullArgumentCase>
            {
                new(() => tmdb.PrepareCalculation(rawDataContainer: null!), parameterName),
                new(() => omdb.PrepareCalculation(rawDataContainer: null!), parameterName),
                new(() => steam.PrepareCalculation(rawDataContainer: null!), parameterName),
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
            var movie = CreateOmdbSample();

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
            var basic = new BasicAppraisalCommon();
            var tmdb = CreateAppraiserWithAllArguments(new TmdbNormalizedAppraisal(basic));
            var omdb = CreateAppraiserWithAllArguments(new OmdbNormalizedAppraisal(basic));
            var steam = CreateAppraiserWithAllArguments(new SteamNormalizedAppraisal(basic));
            var tmdbMovie = CreateTmdbSample();
            var omdbMovie = CreateOmdbSample();
            var game = CreateSteamSample();

            // Act.
            Action rateTmdb = () => tmdb.GetRatings(tmdbMovie, outputResults: false);
            Action rateOmdb = () => omdb.GetRatings(omdbMovie, outputResults: false);
            Action rateSteam = () => steam.GetRatings(game, outputResults: false);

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
            var movie = CreateTmdbSample();
            var batch = new[]
            {
                CreateTmdbMovie(MinVotes, MinAverage, popularity: 10),
                movie,
                CreateTmdbMovie(MaxVotes, MaxAverage, popularity: 18),
            };
            var appraiser = CreatePreparedAppraiser(
                new TmdbNormalizedAppraisal(new BasicAppraisalNormalized()),
                batch,
                nameof(TmdbMovieInfo.Popularity),
                item => item.Popularity
            );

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
            var movie = CreateOmdbSample();
            var batch = new[]
            {
                CreateOmdbMovie(MinVotes, MinAverage, metascore: 20),
                movie,
                CreateOmdbMovie(MaxVotes, MaxAverage, metascore: 100),
            };
            var appraiser = CreatePreparedAppraiser(
                new OmdbNormalizedAppraisal(new BasicAppraisalNormalized()),
                batch,
                nameof(OmdbMovieInfo.Metascore),
                item => item.Metascore
            );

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
            var game = CreateSteamSample();
            var batch = new[]
            {
                CreateSteamGame(discountPercent: 0, initialPrice: 8.00, finalPrice: 8.00m),
                game,
                CreateSteamGame(discountPercent: 50, initialPrice: 24.00, finalPrice: 12.00m),
            };
            var appraiser = CreatePreparedAppraiser(
                new SteamNormalizedAppraisal(new BasicAppraisalNormalized()),
                batch,
                nameof(SteamGameInfo.Price),
                item => decimal.ToDouble(item.Price)
            );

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

        private static Appraiser<T> CreatePreparedAppraiser<T>(
            IAppraisal<T> appraisal,
            T[] batch,
            string parameter,
            Func<T, double> selector
        ) where T : BasicInfo
        {
            var data = AppraisalDataGenerator.Instance.CreateVoteData(batch);
            data.AddParameter(parameter, MinMaxDenominator.CreateForCollection(batch, selector));
            appraisal.PrepareCalculation(data);
            return CreateAppraiserWithAllArguments(appraisal);
        }

        private static TmdbMovieInfo CreateTmdbSample()
        {
            return CreateTmdbMovie(votes: 30, average: 6, popularity: 13);
        }

        private static OmdbMovieInfo CreateOmdbSample()
        {
            return CreateOmdbMovie(votes: 50, average: 5, metascore: 70);
        }

        private static SteamGameInfo CreateSteamSample()
        {
            return CreateSteamGame(discountPercent: 25, initialPrice: 13.00, finalPrice: 9.75m);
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
