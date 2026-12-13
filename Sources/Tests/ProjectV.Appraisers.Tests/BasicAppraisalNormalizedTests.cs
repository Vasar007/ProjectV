using System;
using System.Collections.Generic;
using AwesomeAssertions;
using ProjectV.Appraisers.Appraisals;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using Xunit;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class BasicAppraisalNormalizedTests
    {
        private const int MinVotes = 10;
        private const int MaxVotes = 90;
        private const double MinAverage = 4;
        private const double MaxAverage = 8;
        private const int SampleVotes = 30;
        private const double SampleAverage = 6;

        public BasicAppraisalNormalizedTests()
        {
        }

        #region PrepareCalculation Tests

        [Fact]
        public void PrepareCalculation_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();

            var actions = new List<(Action act, string paramName)>
            {
                (() => appraisal.PrepareCalculation(rawDataContainer: null!), "rawDataContainer"),
            };

            // Act. / Assert.
            foreach ((Action act, string paramName) in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(paramName);
            }
        }

        [Fact]
        public void PrepareCalculation_ReplacesBothRangesForTheNextBatch()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();
            var item = CreateItem(SampleVotes, SampleAverage);
            var first = CreateVoteData(CreateItem(MinVotes, MinAverage), item, CreateItem(MaxVotes, MaxAverage));
            var second = CreateVoteData(item, CreateItem(votes: 50, average: MaxAverage));
            appraisal.PrepareCalculation(first);

            // Act.
            appraisal.PrepareCalculation(second);
            double rating = appraisal.CalculateRating(item);

            // Assert.
            rating.Should().Be(0);
        }

        #endregion

        #region CalculateRating Tests

        [Theory]
        [InlineData(MinVotes, MinAverage, 0.0)]
        [InlineData(MaxVotes, MaxAverage, 2.0)]
        [InlineData(SampleVotes, 6.5, 0.875)]
        public void CalculateRating_AddsTheTwoNormalizedValues(int votes, double average, double expected)
        {
            // Arrange.
            var item = CreateItem(votes, average);
            var data = CreateVoteData(CreateItem(MinVotes, MinAverage), item, CreateItem(MaxVotes, MaxAverage));
            var appraisal = new BasicAppraisalNormalized();
            appraisal.PrepareCalculation(data);

            // Act.
            double rating = appraisal.CalculateRating(item);

            // Assert.
            rating.Should().Be(expected);
        }

        [Theory]
        [InlineData(SampleVotes, MinAverage, SampleVotes, MaxAverage)]
        [InlineData(MinVotes, SampleAverage, MaxVotes, SampleAverage)]
        public void CalculateRating_ConstantFieldContributesZero(
            int lowVotes,
            double lowAverage,
            int highVotes,
            double highAverage
        )
        {
            // Arrange.
            var low = CreateItem(lowVotes, lowAverage);
            var high = CreateItem(highVotes, highAverage);
            var appraisal = new BasicAppraisalNormalized();
            appraisal.PrepareCalculation(CreateVoteData(low, high));

            // Act.
            double rating = appraisal.CalculateRating(high);

            // Assert.
            rating.Should().Be(1);
        }

        [Fact]
        public void CalculateRating_RequiresPreparation()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();
            var item = CreateItem(SampleVotes, SampleAverage);

            // Act.
            Action calculate = () => appraisal.CalculateRating(item);

            // Assert.
            calculate.Should().ThrowExactly<InvalidOperationException>();
        }

        [Fact]
        public void CalculateRating_RejectsPartialPreparationWithoutTheAverageRange()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();
            var item = CreateItem(SampleVotes, SampleAverage);
            var data = CreateVoteCountData(item);

            // Act.
            Action prepare = () => appraisal.PrepareCalculation(data);
            Action calculate = () => appraisal.CalculateRating(item);

            // Assert.
            prepare.Should().ThrowExactly<ArgumentException>().WithParameterName("parameterName");
            calculate.Should().ThrowExactly<InvalidOperationException>();
        }

        [Fact]
        public void CalculateRating_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();
            var data = CreateVoteData(CreateItem(MinVotes, MinAverage), CreateItem(MaxVotes, MaxAverage));
            appraisal.PrepareCalculation(data);

            var actions = new List<(Action act, string paramName)>
            {
                (() => appraisal.CalculateRating(entity: null!), "entity"),
            };

            // Act. / Assert.
            foreach ((Action act, string paramName) in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(paramName);
            }
        }

        #endregion

        #region Helper Methods

        private static BasicInfo CreateItem(int votes, double average)
        {
            return AppraisalDataGenerator.Instance.CreateItem(votes, average);
        }

        private static RawDataContainer CreateVoteCountData(params BasicInfo[] items)
        {
            return AppraisalDataGenerator.Instance.CreateVoteCountData(items);
        }

        private static RawDataContainer CreateVoteData(params BasicInfo[] items)
        {
            return AppraisalDataGenerator.Instance.CreateVoteData(items);
        }

        #endregion
    }
}
