using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Acolyte.Exceptions;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Crawlers.Tests.Helpers;
using ProjectV.Crawlers.Tests.Helpers.Generators.Crawlers;
using ProjectV.Crawlers.Tests.Helpers.Stubs.Crawlers;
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
            using var manager = CreateManager();
            var actions = new List<Action>
            {
                () => manager.Add(item: null!),
                () => manager.Remove(item: null!),
            };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("item");
            }
        }

        [Fact]
        public void Remove_RegisteredCrawler_ReturnsTrueOnlyOnTheFirstCall()
        {
            // Arrange.
            using var manager = CreateManager();
            using var crawler = CreateCrawler(id: 1);
            manager.Add(crawler);

            // Act.
            bool removed = manager.Remove(crawler);
            bool removedAgain = manager.Remove(crawler);

            // Assert.
            using var scope = new AssertionScope();
            removed.Should().BeTrue();
            removedAgain.Should().BeFalse();
        }

        [Fact]
        public void Dispose_ReleasesOnlyRegisteredCrawlersAndOnlyOnce()
        {
            // Arrange.
            var manager = CreateManager();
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

            // Act.
            var flow = manager.CreateFlow();
            using var results = new CrawlerResults(flow.OutputBlock);
            await flow.ProcessAsync(new[] { MovieTitle }).WaitAsync(Timeout);
            await results.Completion.WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            results.ThingIds.Should().BeEquivalentTo(new[] { firstId, lastId });
            first.OutputResults.Should().Be(outputResults);
            last.OutputResults.Should().Be(outputResults);
            removed.OutputResults.Should().BeNull();
        }

        [Fact]
        public async Task CreateFlow_CrawlerOfAnotherAuthor_SearchesForOneTitleAtATime()
        {
            // Arrange.
            using var manager = CreateManager();
            var crawler = new StubSequentialCrawler();
            manager.Add(crawler);
            var flow = manager.CreateFlow();
            using var results = new CrawlerResults(flow.OutputBlock);

            // Act.
            await flow.ProcessAsync(new[] { MovieTitle, "Dune", "Solaris", "Moon" }).WaitAsync(Timeout);
            await results.Completion.WaitAsync(Timeout);

            // Assert.
            crawler.MaxOpenSearches.Should().Be(1);
        }

        [Fact]
        public async Task CreateFlow_CrawlerThrowsBeforeEnumeration_ReportsTheOriginalException()
        {
            // Arrange.
            var failure = new InvalidOperationException("The crawler cannot start the search.");
            using var manager = CreateManager();
            manager.Add(CreateFailingCrawler(failure, failDuringEnumeration: false));
            var flow = manager.CreateFlow();
            var process = () => flow.ProcessAsync(new[] { MovieTitle }).WaitAsync(Timeout);

            // Act & Assert.
            var error = await process.Should().ThrowExactlyAsync<AggregateException>();
            error.Which.Flatten().InnerExceptions.Should().Contain(cause => ReferenceEquals(cause, failure));
        }

        [Fact]
        public async Task CreateFlow_CrawlerIsCanceledBeforeEnumeration_ReportsTheCancellation()
        {
            // Arrange.
            var failure = new OperationCanceledException("The crawler gave up before the search.");
            using var manager = CreateManager();
            manager.Add(CreateFailingCrawler(failure, failDuringEnumeration: false));
            var flow = manager.CreateFlow();
            var process = () => flow.ProcessAsync(new[] { MovieTitle }).WaitAsync(Timeout);

            // Act & Assert.
            var error = await process.Should().ThrowExactlyAsync<AggregateException>();
            error.Which.Flatten().InnerExceptions.Should().ContainSingle()
                .Which.InnerException.Should().BeSameAs(failure);
        }

        [Fact]
        public async Task CreateFlow_CrawlerFailsDuringEnumeration_PreservesTheCauseOfTheFailedTask()
        {
            // Arrange.
            var failure = new InvalidOperationException("The crawler cannot read the first result.");
            using var manager = CreateManager();
            manager.Add(CreateFailingCrawler(failure, failDuringEnumeration: true));
            var flow = manager.CreateFlow();
            var process = () => flow.ProcessAsync(new[] { MovieTitle }).WaitAsync(Timeout);

            // Act & Assert.
            var error = await process.Should().ThrowExactlyAsync<AggregateException>();
            error.Which.Flatten().InnerExceptions.Should().Contain(
                cause => cause is TaskFaultedException && ReferenceEquals(cause.InnerException, failure)
            );
        }

        #endregion

        #region Helper Methods

        private static CrawlersManager CreateManager()
        {
            return TestCrawlersCreator.CreateManager();
        }

        private static StubCrawler CreateCrawler(int id)
        {
            return TestCrawlersCreator.CreateCrawler(id, MovieTitle);
        }

        private static StubFailingCrawler CreateFailingCrawler(Exception failure, bool failDuringEnumeration)
        {
            return TestCrawlersCreator.CreateFailingCrawler(failure, failDuringEnumeration);
        }

        #endregion
    }
}
