using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using AwesomeAssertions;
using ProjectV.Models.Data;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class CrawlersFlowTests
    {
        private const string Title = "Arrival";
        private const string Failure = "Provider failed";
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CrawlersFlowTests()
        {
        }

        [Fact]
        public async Task ProcessAsync_FailsWhenAnotherCrawlerReturnsAfterTheOutputFaults()
        {
            // Arrange.
            var flow = new CrawlersFlow([FailAfterPeerStarts, ReturnLateMatch]);
            using var link = flow.OutputBlock.LinkTo(DataflowBlock.NullTarget<BasicInfo>());

            // Act.
            var processing = flow.ProcessAsync(new[] { Title });
            try
            {
                await Task.WhenAny(flow.OutputBlock.Completion).WaitAsync(Timeout);
            }
            finally
            {
                _release.TrySetResult();
            }

            // Assert.
            flow.OutputBlock.Completion.IsFaulted.Should().BeTrue();
            await Task.WhenAny(processing).WaitAsync(Timeout);
            processing.IsFaulted.Should().BeTrue();
            processing.Exception!.ToString().Should().Contain(Failure);
        }

        #region Helper Methods

        private async IAsyncEnumerable<BasicInfo> FailAfterPeerStarts(string title)
        {
            await _started.Task.WaitAsync(Timeout);
            if (title == Title)
            {
                throw new InvalidOperationException(Failure);
            }

            yield break;
        }

        private async IAsyncEnumerable<BasicInfo> ReturnLateMatch(string title)
        {
            _started.TrySetResult();
            await _release.Task.WaitAsync(Timeout);
            yield return new BasicInfo(1, title, 12, 7.5);
        }

        #endregion
    }
}
