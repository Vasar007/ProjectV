using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Crawlers.Tests.Helpers.Stubs.Crawlers;
using ProjectV.Models.Data;
using Xunit;

namespace ProjectV.Crawlers.Tests
{
    [Trait("Category", "Integration")]
    public sealed class CrawlersManagerTests
    {
        private const string MovieTitle = "Arrival";

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public CrawlersManagerTests()
        {
        }

        #region Registration Tests

        [Fact]
        public void Registration_RejectsNullCrawlers()
        {
            // Arrange.
            using var manager = new CrawlersManager(outputResults: false);
            var actions = new List<Action>
            {
                () => manager.Add(item: null!),
                () => manager.Remove(item: null!),
            };

            // Act. / Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("item");
            }
        }

        [Fact]
        public void Dispose_ReleasesOnlyRegisteredCrawlersAndOnlyOnce()
        {
            // Arrange.
            var manager = new CrawlersManager(outputResults: false);
            var retained = CreateCrawler(1);
            using var removed = CreateCrawler(2);
            manager.Add(retained);
            manager.Add(retained);
            manager.Add(removed);
            manager.Remove(removed);

            // Act.
            manager.Dispose();
            manager.Dispose();

            // Assert.
            using var scope = new AssertionScope();
            retained.DisposalCount.Should().Be(1);
            removed.DisposalCount.Should().Be(0);
        }

        #endregion

        #region CreateFlow Tests

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CreateFlow_ForwardsTheQueryAndOutputFlagToEachRegisteredCrawlerOnce(bool outputResults)
        {
            // Arrange.
            const int firstId = 1;
            const int lastId = 3;
            using var manager = new CrawlersManager(outputResults);
            var first = CreateCrawler(firstId);
            using var removed = CreateCrawler(2);
            var last = CreateCrawler(lastId);
            manager.Add(first);
            manager.Add(first);
            manager.Add(removed);
            manager.Add(last);
            manager.Remove(removed);
            var received = new ConcurrentBag<int>();
            var sink = new ActionBlock<BasicInfo>(item => received.Add(item.ThingId));

            // Act.
            var flow = manager.CreateFlow();
            using var link = flow.OutputBlock.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
            await flow.ProcessAsync(new[] { MovieTitle }).WaitAsync(Timeout);
            await sink.Completion.WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            received.Should().BeEquivalentTo(new[] { firstId, lastId });
            first.OutputResults.Should().Be(outputResults);
            last.OutputResults.Should().Be(outputResults);
            removed.OutputResults.Should().BeNull();
        }

        #endregion

        #region Helper Methods

        private static StubCrawler CreateCrawler(int id)
        {
            return new StubCrawler($"Crawler {id}", new BasicInfo(id, MovieTitle, 50, 8.25));
        }

        #endregion
    }
}
