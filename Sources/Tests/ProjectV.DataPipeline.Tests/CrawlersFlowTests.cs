using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.DataPipeline.Tests.Helpers;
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

        public CrawlersFlowTests()
        {
        }

        [Fact]
        public async Task ProcessAsync_FailsWhenAnotherCrawlerReturnsAfterTheOutputFaults()
        {
            // Arrange.
            using var fixture = new CrawlersFlowFixture(Title, Failure, Timeout);
            var flow = fixture.Flow;

            // Act.
            var processing = flow.ProcessAsync(new[] { Title });
            await Task.WhenAny(flow.OutputBlock.Completion).WaitAsync(Timeout);
            fixture.ReleaseLateMatch();

            // Assert.
            flow.OutputBlock.Completion.IsFaulted.Should().BeTrue();
            await Task.WhenAny(processing).WaitAsync(Timeout);
            processing.IsFaulted.Should().BeTrue();
            processing.Exception!.ToString().Should().Contain(Failure);
        }

        [Fact]
        public async Task ProcessAsync_WithoutCrawlers_CompletesWithoutResults()
        {
            // Arrange.
            var flow = new CrawlersFlow([]);
            using var output = new FlowOutput<BasicInfo>(flow.OutputBlock);

            // Act.
            var results = await output.CollectAsync(flow.ProcessAsync([Title]), Timeout);

            // Assert.
            results.Should().BeEmpty();
        }
    }
}
