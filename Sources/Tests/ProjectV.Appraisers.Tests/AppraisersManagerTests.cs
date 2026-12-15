using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers.Tests.Helpers;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Appraisers.Tests.Helpers.Stubs.Appraisals;
using ProjectV.Models.Data;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class AppraisersManagerTests
    {
        private const int VoteCount = 12;
        private const double VoteAverage = 8.25;
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        public AppraisersManagerTests()
        {
        }

        #region Add Tests

        [Fact]
        public void Add_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var manager = CreateManager();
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
            var manager = CreateManager();
            var appraiser = CreateBasicAppraiser();
            var first = CreateItem(VoteCount, VoteAverage);
            var second = CreateItem(votes: 30, average: 6.5);

            // Act.
            manager.Add(appraiser);
            manager.Add(appraiser);
            var flow = manager.CreateFlow();
            using var output = new AppraisalResults(flow.OutputBlock);
            var ratings = await output.CollectAsync(flow.ProcessAsync([first, second]), Timeout);

            // Assert.
            double[] expected = { first.VoteAverage, second.VoteAverage };
            ratings.Select(rating => rating.RatingValue).Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task Add_DistinctAppraisersForOneType_ProducesBothRatings()
        {
            // Arrange.
            var manager = CreateManager();
            var item = CreateItem(VoteCount, VoteAverage);

            // Act.
            manager.Add(CreateBasicAppraiser());
            manager.Add(new RecordingAppraiser());
            var flow = manager.CreateFlow();
            using var output = new AppraisalResults(flow.OutputBlock);
            var ratings = await output.CollectAsync(flow.ProcessAsync([item]), Timeout);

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
            var manager = CreateManager();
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
            var manager = CreateManager();
            var basic = CreateBasicAppraiser();
            manager.Add(basic);
            manager.Add(CreateMovieAppraiser());
            var movie = CreateMovie();

            // Act.
            bool removed = manager.Remove(basic);
            bool removedAgain = manager.Remove(basic);
            var flow = manager.CreateFlow();
            using var output = new AppraisalResults(flow.OutputBlock);
            var ratings = await output.CollectAsync(flow.ProcessAsync([movie]), Timeout);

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
            var flow = manager.CreateFlow();
            using var output = new AppraisalResults(flow.OutputBlock);
            var ratings = await output.CollectAsync(flow.ProcessAsync([item]), Timeout);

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
            var manager = CreateManager();
            var basic = CreateBasicAppraiser();
            var item = CreateItem(VoteCount, VoteAverage);
            manager.Add(basic);
            var firstFlow = manager.CreateFlow();

            // Act.
            manager.Remove(basic);
            manager.Add(new RecordingAppraiser());
            var secondFlow = manager.CreateFlow();
            using var firstOutput = new AppraisalResults(firstFlow.OutputBlock);
            using var secondOutput = new AppraisalResults(secondFlow.OutputBlock);
            var first = await firstOutput.CollectAsync(firstFlow.ProcessAsync([item]), Timeout);
            var second = await secondOutput.CollectAsync(secondFlow.ProcessAsync([item]), Timeout);

            // Assert.
            using var scope = new AssertionScope();
            first.Should().ContainSingle().Which.RatingValue.Should().Be(item.VoteAverage);
            second.Should().ContainSingle().Which.RatingValue.Should().Be(item.VoteCount);
        }

        #endregion

        #region Helper Methods

        private static AppraisersManager CreateManager()
        {
            return TestAppraisersCreator.CreateManager();
        }

        private static IAppraiser CreateMovieAppraiser()
        {
            return TestAppraisersCreator.CreateMovieAppraiser();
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
