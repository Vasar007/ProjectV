using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Data;
using Xunit;

namespace ProjectV.Models.Tests.Data
{
    [Trait("Category", "Unit")]
    public sealed class BasicInfoEqualityTests
    {
        private const int ItemId = 42;
        private const string Title = "Arrival";
        private const int VoteCount = 100;
        private const double VoteAverage = 8.0;
        private const double BoundaryBaseline = 0.0;

        public BasicInfoEqualityTests()
        {
        }

        #region Equality Tests

        [Theory]
        [InlineData(VoteAverage)]
        [InlineData(double.NaN)]
        public void Equals_SameInstance_CannotEnterTheSetTwice(double average)
        {
            // Arrange.
            var item = CreateItem(ItemId, Title, VoteCount, average);
            var seen = new HashSet<BasicInfo> { item };

            // Act.
            bool addedAgain = seen.Add(item);

            // Assert.
            addedAgain.Should().BeFalse();
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(0.0000009)]
        public void Equals_WithinVoteTolerance_MatchesTheSameDictionaryKey(double difference)
        {
            // Arrange.
            const double expectedRating = 9.5;
            var original = CreateItem(ItemId, Title, VoteCount, VoteAverage);
            var copy = CreateItem(ItemId, Title, VoteCount, VoteAverage + difference);
            var ratings = new Dictionary<BasicInfo, double> { [original] = expectedRating };

            // Act.
            bool found = ratings.TryGetValue(copy, out double rating);

            // Assert.
            using var scope = new AssertionScope();
            found.Should().BeTrue();
            rating.Should().Be(expectedRating);
            (original == copy).Should().BeTrue();
            (original != copy).Should().BeFalse();
        }

        public static TheoryData<int, string, int, double> ChangedFields => new()
        {
            { ItemId + 1, Title, VoteCount, BoundaryBaseline },
            { ItemId, Title.ToLowerInvariant(), VoteCount, BoundaryBaseline },
            { ItemId, Title, VoteCount + 1, BoundaryBaseline },
            { ItemId, Title, VoteCount, 0.000001 },
        };

        [Theory]
        [MemberData(nameof(ChangedFields))]
        public void Equals_ChangedField_DistinguishesBothItems(
            int id,
            string title,
            int votes,
            double average
        )
        {
            // Arrange.
            // A zero baseline avoids rounding the difference at the exact tolerance.
            var original = CreateItem(ItemId, Title, VoteCount, BoundaryBaseline);
            var changed = CreateItem(id, title, votes, average);

            // Act.
            bool equal = original.Equals(changed);

            // Assert.
            using var scope = new AssertionScope();
            equal.Should().BeFalse();
            changed.Equals(original).Should().BeFalse();
            (original == changed).Should().BeFalse();
            (original != changed).Should().BeTrue();
        }

        [Fact]
        public void Equals_NullItem_IsDifferent()
        {
            // Arrange.
            var item = CreateItem(ItemId, Title, VoteCount, VoteAverage);

            // Act.
            bool equal = item.Equals(other: null);

            // Assert.
            using var scope = new AssertionScope();
            equal.Should().BeFalse();
            (item == null).Should().BeFalse();
            (null != item).Should().BeTrue();
        }

        #endregion

        #region Helper Methods

        private static BasicInfo CreateItem(int id, string title, int votes, double average)
        {
            return new BasicInfo(id, title, votes, average);
        }

        #endregion
    }
}
