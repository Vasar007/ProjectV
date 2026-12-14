using System;
using System.Collections.Generic;
using AwesomeAssertions;
using ProjectV.Appraisers.Appraisals;
using ProjectV.Appraisers.Tests.Helpers.Generators.Appraisals;
using ProjectV.Appraisers.Tests.TestCases;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using ProjectV.Tests.Cases;
using Xunit;
using static ProjectV.Appraisers.Tests.TestCases.NormalizationSamples;

namespace ProjectV.Appraisers.Tests
{
    [Trait("Category", "Unit")]
    public sealed class BasicAppraisalNormalizedTests
    {
        public BasicAppraisalNormalizedTests()
        {
        }

        #region PrepareCalculation Tests

        [Fact]
        public void PrepareCalculation_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();

            var cases = new List<NullArgumentCase>
            {
                new(() => appraisal.PrepareCalculation(rawDataContainer: null!), "rawDataContainer"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Fact]
        public void PrepareCalculation_ReplacesBothRangesForTheNextBatch()
        {
            // Arrange.
            var appraisal = new BasicAppraisalNormalized();
            var item = CreateItem(SampleVotes, SampleAverage);
            var first = CreateVoteData([CreateItem(MinVotes, MinAverage), item, CreateItem(MaxVotes, MaxAverage)]);
            var second = CreateVoteData([item, CreateItem(votes: 50, average: MaxAverage)]);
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
        [ClassData(typeof(NormalizedRatingCases))]
        public void CalculateRating_AddsTheTwoNormalizedValues(TestCase<NormalizedRating> testCase)
        {
            // Arrange.
            var sample = testCase.Value;
            var item = CreateItem(sample.Votes, sample.Average);
            var data = CreateVoteData([CreateItem(MinVotes, MinAverage), item, CreateItem(MaxVotes, MaxAverage)]);
            var appraisal = new BasicAppraisalNormalized();
            appraisal.PrepareCalculation(data);

            // Act.
            double rating = appraisal.CalculateRating(item);

            // Assert.
            rating.Should().Be(sample.ExpectedRating);
        }

        [Theory]
        [ClassData(typeof(ConstantFieldRangeCases))]
        public void CalculateRating_ConstantFieldContributesZero(TestCase<ConstantFieldRange> testCase)
        {
            // Arrange.
            var range = testCase.Value;
            var low = CreateItem(range.LowVotes, range.LowAverage);
            var high = CreateItem(range.HighVotes, range.HighAverage);
            var appraisal = new BasicAppraisalNormalized();
            appraisal.PrepareCalculation(CreateVoteData([low, high]));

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
            var data = CreateVoteCountData([item]);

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
            var data = CreateVoteData([CreateItem(MinVotes, MinAverage), CreateItem(MaxVotes, MaxAverage)]);
            appraisal.PrepareCalculation(data);

            var cases = new List<NullArgumentCase>
            {
                new(() => appraisal.CalculateRating(entity: null!), "entity"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        #endregion

        #region Helper Methods

        private static BasicInfo CreateItem(int votes, double average)
        {
            return AppraisalDataGenerator.Instance.CreateItem(votes, average);
        }

        private static RawDataContainer CreateVoteCountData(BasicInfo[] items)
        {
            return AppraisalDataGenerator.Instance.CreateVoteCountData(items);
        }

        private static RawDataContainer CreateVoteData(BasicInfo[] items)
        {
            return AppraisalDataGenerator.Instance.CreateVoteData(items);
        }

        #endregion
    }
}
