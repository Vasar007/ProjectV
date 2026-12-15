using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using AwesomeAssertions;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class InputtersFlowTests
    {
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
            var flow = new InputtersFlow([_ => [ValidTitle]]);

            // Act.
            var output = await CollectOutputAsync(flow);

            // Assert.
            output.Should().Equal(ValidTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithOnlyShortTitles_CompletesWithoutOutput()
        {
            // Arrange.
            var flow = new InputtersFlow([_ => [string.Empty, "M", ShortTitle]]);

            // Act.
            var output = await CollectOutputAsync(flow);

            // Assert.
            output.Should().BeEmpty();
        }

        [Fact]
        public async Task ProcessAsync_AfterTwoLetterTitle_EmitsLongerTitles()
        {
            // Arrange.
            const string longerTitle = "Moon";
            var flow = new InputtersFlow([_ => [ShortTitle, ValidTitle, longerTitle]]);

            // Act.
            var output = await CollectOutputAsync(flow);

            // Assert.
            flow.MinWordLength.Should().Be(2);
            output.Should().Equal(ValidTitle, longerTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithRepeatedTitles_KeepsEachDistinctSpellingOnce()
        {
            // Arrange.
            const string lowerCaseTitle = "her";
            const string lastTitle = "Arrival";
            var titles = new[] { ValidTitle, ValidTitle, lowerCaseTitle, ValidTitle, lastTitle, lowerCaseTitle };
            var flow = new InputtersFlow([_ => titles]);

            // Act.
            var output = await CollectOutputAsync(flow);

            // Assert.
            output.Should().Equal(ValidTitle, lowerCaseTitle, lastTitle);
        }

        [Fact]
        public async Task ProcessAsync_WithDuplicateAcrossSources_EmitsSharedTitleOnceAndBothLaterTitles()
        {
            // Arrange.
            const string firstTitle = "Alien";
            const string secondTitle = "Solaris";
            var flow = new InputtersFlow(
                [
                    _ => [ValidTitle, firstTitle],
                    _ => [ValidTitle, secondTitle],
                ]
            );

            // Act.
            var output = await CollectOutputAsync(flow);

            // Assert.
            output.Should().BeEquivalentTo(new[] { ValidTitle, firstTitle, secondTitle });
        }

        #endregion

        #region Helper Methods

        private static async Task<IReadOnlyList<string>> CollectOutputAsync(InputtersFlow flow)
        {
            var output = new List<string>();
            var sink = new ActionBlock<string>(output.Add);
            using var link = flow.OutputBlock.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });

            var processing = flow.ProcessAsync(new[] { "storage" }, completeFlowOnFinish: true);
            await Task.WhenAll(processing, sink.Completion).WaitAsync(Timeout);
            return output;
        }

        #endregion
    }
}
