using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Data;
using ProjectV.Models.Tests.TestCases;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.Models.Tests.Data
{
    [Trait("Category", "Unit")]
    public sealed class BasicInfoEqualityTests
    {
        private const double SampleAverage = 8.0;

        private static readonly BasicInfoFields Original = ChangedBasicInfoCases.Original;

        public BasicInfoEqualityTests()
        {
        }

        #region Equality Tests

        [Theory]
        [InlineData(SampleAverage)]
        [InlineData(double.NaN)]
        public void Equals_SameInstance_CannotEnterTheSetTwice(double average)
        {
            // Arrange.
            var item = CreateItem(Original with { VoteAverage = average });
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
            var original = CreateItem(Original with { VoteAverage = SampleAverage });
            var copy = CreateItem(Original with { VoteAverage = SampleAverage + difference });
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

        [Theory]
        [ClassData(typeof(ChangedBasicInfoCases))]
        public void Equals_ChangedField_DistinguishesBothItems(TestCase<BasicInfoFields> testCase)
        {
            // Arrange.
            var original = CreateItem(Original);
            var changed = CreateItem(testCase.Value);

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
            var item = CreateItem(Original with { VoteAverage = SampleAverage });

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

        private static BasicInfo CreateItem(BasicInfoFields fields)
        {
            return new BasicInfo(fields.ItemId, fields.Title, fields.VoteCount, fields.VoteAverage);
        }

        #endregion
    }
}
