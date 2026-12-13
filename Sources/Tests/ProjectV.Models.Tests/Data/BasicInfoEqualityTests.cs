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
        #region Equality Tests

        [Theory]
        [InlineData(0.0)]
        [InlineData(0.0000009)]
        public void Equals_WithinVoteTolerance_MatchesTheSameDictionaryKey(double difference)
        {
            // Arrange.
            var original = CreateItem(42, "Arrival", 100, 8.0);
            var copy = CreateItem(42, "Arrival", 100, 8.0 + difference);
            var ratings = new Dictionary<BasicInfo, double> { [original] = 9.5 };

            // Act.
            bool found = ratings.TryGetValue(copy, out double rating);

            // Assert.
            using var scope = new AssertionScope();
            found.Should().BeTrue();
            rating.Should().Be(9.5);
            (original == copy).Should().BeTrue();
            (original != copy).Should().BeFalse();
        }

        [Theory]
        [InlineData(43, "Arrival", 100, 0.0)]
        [InlineData(42, "arrival", 100, 0.0)]
        [InlineData(42, "Arrival", 101, 0.0)]
        [InlineData(42, "Arrival", 100, 0.000001)]
        public void Equals_ChangedField_DistinguishesBothItems(
            int id,
            string title,
            int votes,
            double average
        )
        {
            // Arrange.
            // A zero baseline avoids rounding the difference at the exact tolerance.
            var original = CreateItem(42, "Arrival", 100, 0.0);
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
            var item = CreateItem(42, "Arrival", 100, 8.0);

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
