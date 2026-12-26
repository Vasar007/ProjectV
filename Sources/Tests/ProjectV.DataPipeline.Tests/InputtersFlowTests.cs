using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.DataPipeline.Tests.Helpers;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class InputtersFlowTests
    {
        private const string StorageName = "storage";
        private const string ShortTitle = "Up";
        private const string ValidTitle = "Her";
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public InputtersFlowTests()
        {
        }

        #region ProcessAsync Tests

        [Fact]
        public async Task ProcessAsync_WithSingleUniqueItem_EmitsItDownstream()
        {
            // Arrange.
            using var fixture = new InputtersFlowFixture([[ValidTitle]]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().Equal(ValidTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithoutInputters_CompletesWithoutOutput()
        {
            // Arrange.
            using var fixture = new InputtersFlowFixture([]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().BeEmpty();
        }

        [Fact]
        public async Task ProcessAsync_WithOnlyShortTitles_CompletesWithoutOutput()
        {
            // Arrange.
            using var fixture = new InputtersFlowFixture([[string.Empty, "M", ShortTitle]]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().BeEmpty();
        }

        [Fact]
        public async Task ProcessAsync_AfterTwoLetterTitle_EmitsLongerTitles()
        {
            // Arrange.
            const string longerTitle = "Moon";
            using var fixture = new InputtersFlowFixture([[ShortTitle, ValidTitle, longerTitle]]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            fixture.Flow.MinWordLength.Should().Be(2);
            output.Should().Equal(ValidTitle, longerTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithRepeatedTitles_KeepsEachDistinctSpellingOnce()
        {
            // Arrange.
            const string lowerCaseTitle = "her";
            const string lastTitle = "Arrival";
            var titles = new[] { ValidTitle, ValidTitle, lowerCaseTitle, ValidTitle, lastTitle, lowerCaseTitle };
            using var fixture = new InputtersFlowFixture([titles]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().Equal(ValidTitle, lowerCaseTitle, lastTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithSpacesAroundTitles_TrimsBeforeTheLengthAndDuplicateFilters()
        {
            // Arrange.
            var titles = new[] { $" {ShortTitle} ", $" {ValidTitle}\t", ValidTitle, $"{ValidTitle} " };
            using var fixture = new InputtersFlowFixture([titles]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().Equal(ValidTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithNullOrBlankTitles_EmitsTheNextValidTitle()
        {
            // Arrange.
            using var fixture = new InputtersFlowFixture([[null!, "    ", ValidTitle]]);

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().Equal(ValidTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithDuplicateAcrossSources_EmitsSharedTitleOnceAndBothLaterTitles()
        {
            // Arrange.
            const string firstTitle = "Alien";
            const string secondTitle = "Solaris";
            using var fixture = new InputtersFlowFixture(
                [
                    [ValidTitle, firstTitle],
                    [ValidTitle, secondTitle],
                ]
            );

            // Act.
            var processing = fixture.Flow.ProcessAsync([StorageName], completeFlowOnFinish: true);
            var output = await fixture.Output.CollectAsync(processing, Timeout);

            // Assert.
            output.Should().BeEquivalentTo(new[] { ValidTitle, firstTitle, secondTitle });
        }

        #endregion
    }
}
