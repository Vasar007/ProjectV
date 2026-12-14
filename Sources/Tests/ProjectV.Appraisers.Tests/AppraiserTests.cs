using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class AppraiserTests
    {
        public AppraiserTests()
        {
        }

        #region Appraiser metadata

        [Fact]
        public void Tag_IdentifiesTheAppraisedModel()
        {
            // Arrange.
            var appraiser = CreateAppraiser();

            // Act.
            string tag = appraiser.Tag;

            // Assert.
            tag.Should().Be($"Appraiser<{nameof(BasicInfo)}>");
        }

        [Fact]
        public void TypeId_MatchesTheRegisteredModel()
        {
            // Arrange.
            var appraiser = CreateAppraiser();

            // Act.
            Type type = appraiser.TypeId;

            // Assert.
            type.Should().Be(typeof(BasicInfo));
        }

        [Fact]
        public void RatingName_UsesTheCommonAppraisalName()
        {
            // Arrange.
            var appraiser = CreateAppraiser();

            // Act.
            string name = appraiser.RatingName;

            // Assert.
            name.Should().Be("Common rating");
        }

        #endregion

        #region GetRatings Tests

        [Fact]
        public void GetRatings_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            const string parameterName = "entityInfo";
            var appraiser = CreateAppraiser();
            var cases = new List<NullArgumentCase>
            {
                new(() => appraiser.GetRatings(entityInfo: null!, outputResults: false), parameterName),
                new(() => appraiser.GetRatings(entityInfo: null!, outputResults: true), parameterName),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Fact]
        public void GetRatings_SingleItem_KeepsTheItemAndEmptyRatingId()
        {
            // Arrange.
            var appraiser = CreateAppraiser();
            var item = CreateItem(votes: 10, average: 9.9);

            // Act.
            var rating = appraiser.GetRatings(item, outputResults: false);

            // Assert.
            AssertRating(rating, item);
        }

        [Fact]
        public void GetRatings_ConsecutiveCalls_KeepEachScoreWithItsItem()
        {
            // Arrange.
            var appraiser = CreateAppraiser();
            var items = new[]
            {
                CreateItem(votes: 11, average: 9.7),
                CreateItem(votes: 12, average: 9.8),
                CreateItem(votes: 13, average: 9.9),
            };

            // Act.
            var ratings = items.Select(item => appraiser.GetRatings(item, outputResults: false)).ToArray();

            // Assert.
            for (int i = 0; i < items.Length; i++)
            {
                AssertRating(ratings[i], items[i]);
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(5)]
        [InlineData(10)]
        [InlineData(25)]
        [InlineData(50)]
        [InlineData(100)]
        public void GetRatings_GeneratedItems_PreserveEachVoteAverage(int count)
        {
            // Arrange.
            var appraiser = CreateAppraiser();
            var items = GenerateItems(count);

            // Act.
            var ratings = items.Select(item => appraiser.GetRatings(item, outputResults: false)).ToArray();

            // Assert.
            ratings.Should().HaveCount(count);
            for (int i = 0; i < count; i++)
            {
                AssertRating(ratings[i], items[i]);
            }
        }

        #endregion

        #region Helper Methods

        private static IAppraiser CreateAppraiser()
        {
            return TestAppraisersCreator.CreateBasicAppraiser();
        }

        private static BasicInfo CreateItem(int votes, double average)
        {
            return AppraisalDataGenerator.Instance.CreateItem(votes, average);
        }

        private static IReadOnlyList<BasicInfo> GenerateItems(int count)
        {
            return AppraisalDataGenerator.Instance.GenerateItems(count);
        }

        private static void AssertRating(RatingDataContainer rating, BasicInfo item)
        {
            using var scope = new AssertionScope(item.Title);
            rating.DataHandler.Should().BeSameAs(item);
            rating.RatingValue.Should().Be(item.VoteAverage);
            rating.RatingId.Should().Be(Guid.Empty);
        }

        #endregion
    }
}
