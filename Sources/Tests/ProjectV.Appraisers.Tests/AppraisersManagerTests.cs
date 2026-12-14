using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers.Appraisals.Movie.Tmdb;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Appraisers.Tests.Helpers.Stubs.Appraisals;
using ProjectV.DataPipeline;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class AppraisersManagerTests
    {
        private const int VoteCount = 12;
        private const double VoteAverage = 8.25;

        public AppraisersManagerTests()
        {
        }

        #region Add Tests

        [Fact]
        public void Add_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults: false);
            var cases = new List<NullArgumentCase>
            {
                new(() => manager.Add(item: null!), "item"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Fact]
        public async Task Add_SameInstanceTwice_ProducesOneRatingPerItem()
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults: false);
            var appraiser = CreateBasicAppraiser();
            var first = CreateItem(VoteCount, VoteAverage);
            var second = CreateItem(votes: 30, average: 6.5);

            // Act.
            manager.Add(appraiser);
            manager.Add(appraiser);
            var ratings = await CollectRatingsAsync(manager.CreateFlow(), [first, second]);

            // Assert.
            double[] expected = { first.VoteAverage, second.VoteAverage };
            ratings.Select(rating => rating.RatingValue).Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task Add_DistinctAppraisersForOneType_ProducesBothRatings()
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults: false);
            var item = CreateItem(VoteCount, VoteAverage);

            // Act.
            manager.Add(CreateBasicAppraiser());
            manager.Add(new RecordingAppraiser());
            var ratings = await CollectRatingsAsync(manager.CreateFlow(), [item]);

            // Assert.
            using var scope = new AssertionScope();
            double[] expected = { item.VoteAverage, item.VoteCount };
            ratings.Select(rating => rating.RatingValue).Should().BeEquivalentTo(expected);
            ratings.Should().OnlyContain(rating => ReferenceEquals(rating.DataHandler, item));
        }

        #endregion

        #region Remove Tests

        [Fact]
        public void Remove_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults: false);
            var cases = new List<NullArgumentCase>
            {
                new(() => manager.Remove(item: null!), "item"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Fact]
        public async Task Remove_OnlyAppraiserForOneType_LeavesOtherTypesRegistered()
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults: false);
            var basic = CreateBasicAppraiser();
            manager.Add(basic);
            manager.Add(new Appraiser<TmdbMovieInfo>(new TmdbCommonAppraisal()));
            var movie = CreateMovie();

            // Act.
            bool removed = manager.Remove(basic);
            bool removedAgain = manager.Remove(basic);
            var ratings = await CollectRatingsAsync(manager.CreateFlow(), [movie]);

            // Assert.
            using var scope = new AssertionScope();
            removed.Should().BeTrue();
            removedAgain.Should().BeFalse();
            var rating = ratings.Should().ContainSingle().Which;
            rating.RatingValue.Should().Be(movie.Popularity);
            rating.DataHandler.Should().BeSameAs(movie);
        }

        #endregion

        #region CreateFlow Tests

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CreateFlow_RepeatedRegistration_CallsTheAppraiserOnceWithTheOutputSetting(bool outputResults)
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults);
            var appraiser = new RecordingAppraiser();
            manager.Add(appraiser);
            manager.Add(appraiser);
            var item = CreateItem(votes: 18, average: 7.5);

            // Act.
            var ratings = await CollectRatingsAsync(manager.CreateFlow(), [item]);

            // Assert.
            var call = appraiser.Calls.Should().ContainSingle().Which;
            var rating = ratings.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            call.OutputResults.Should().Be(outputResults);
            rating.Should().BeSameAs(call.Rating);
            rating.DataHandler.Should().BeSameAs(item);
        }

        [Fact]
        public async Task CreateFlow_TakesASnapshotOfRegistrations()
        {
            // Arrange.
            var manager = new AppraisersManager(outputResults: false);
            var basic = CreateBasicAppraiser();
            var item = CreateItem(VoteCount, VoteAverage);
            manager.Add(basic);
            var firstFlow = manager.CreateFlow();

            // Act.
            manager.Remove(basic);
            manager.Add(new RecordingAppraiser());
            var secondFlow = manager.CreateFlow();
            var first = await CollectRatingsAsync(firstFlow, [item]);
            var second = await CollectRatingsAsync(secondFlow, [item]);

            // Assert.
            using var scope = new AssertionScope();
            first.Should().ContainSingle().Which.RatingValue.Should().Be(item.VoteAverage);
            second.Should().ContainSingle().Which.RatingValue.Should().Be(item.VoteCount);
        }

        #endregion

        #region Helper Methods

        private static async Task<IReadOnlyList<RatingDataContainer>> CollectRatingsAsync(
            AppraisersFlow flow,
            BasicInfo[] items
        )
        {
            var results = new List<RatingDataContainer>();
            var sink = new ActionBlock<RatingDataContainer>(results.Add);
            var options = new DataflowLinkOptions { PropagateCompletion = true };
            using var link = flow.OutputBlock.LinkTo(sink, options);

            // Wait for the last rating so that a late duplicate cannot escape the assertion.
            await Task.WhenAll(flow.ProcessAsync(items), sink.Completion).WaitAsync(TimeSpan.FromSeconds(10));
            return results;
        }

        private static IAppraiser CreateBasicAppraiser()
        {
            return TestAppraisersCreator.CreateBasicAppraiser();
        }

        private static BasicInfo CreateItem(int votes, double average)
        {
            return AppraisalDataGenerator.Instance.CreateItem(votes, average);
        }

        private static TmdbMovieInfo CreateMovie()
        {
            return AppraisalDataGenerator.Instance.CreateTmdbMovie(voteCount: 30, voteAverage: 7.5, popularity: 12.5);
        }

        #endregion
    }
}
