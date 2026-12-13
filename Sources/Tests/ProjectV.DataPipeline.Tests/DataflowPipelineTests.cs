using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class DataflowPipelineTests
    {
        private const string FirstTitle = "Orbit";
        private const string SecondTitle = FirstTitle + " II";
        private const double FirstScore = 7.5;
        private const double SecondScore = 8.25;

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public DataflowPipelineTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_RejectsMissingEndpoints()
        {
            // Arrange.
            var input = new InputtersFlow(Array.Empty<Func<string, IEnumerable<string>>>());
            var output = new OutputtersFlow(Array.Empty<Action<RatingDataContainer>>());
            var actions = new List<(Action act, string paramName)>
            {
                (() => CreatePipelineWithAllArguments(inputtersFlow: null!, outputtersFlow: output), "inputtersFlow"),
                (() => CreatePipelineWithAllArguments(inputtersFlow: input, outputtersFlow: null!), "outputtersFlow"),
            };

            // Act. / Assert.
            foreach ((Action act, string paramName) in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(paramName);
            }
        }

        #endregion

        #region Execute Tests

        [Fact]
        public async Task Execute_DeliversEveryMatchToBothDestinationsBeforeReturning()
        {
            // Arrange.
            var first = new ConcurrentBag<RatingDataContainer>();
            var second = new ConcurrentBag<RatingDataContainer>();
            var pipeline = CreatePipeline(first.Add, second.Add);

            // Act.
            await pipeline.Execute(FirstTitle).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            var scores = first.Select(rating => (rating.DataHandler.Title, rating.RatingValue));
            scores.Should().BeEquivalentTo(new[] { (FirstTitle, FirstScore), (SecondTitle, SecondScore) });
            second.Should().BeEquivalentTo(first);
            pipeline.OutputtersFlow.Results.Should().BeEquivalentTo(first);
        }

        [Fact]
        public async Task Execute_CompletesWithoutPublishingARatingWhenTheCrawlerFindsNothing()
        {
            // Arrange.
            var received = new ConcurrentBag<RatingDataContainer>();
            var pipeline = CreatePipeline(received.Add);

            // Act.
            await pipeline.Execute("Unknown").WaitAsync(Timeout);

            // Assert.
            received.Should().BeEmpty();
            pipeline.OutputtersFlow.Results.Should().BeEmpty();
        }

        #endregion

        #region Helper Methods

        private static DataflowPipeline CreatePipelineWithAllArguments(
            InputtersFlow inputtersFlow,
            OutputtersFlow outputtersFlow
        )
        {
            return new DataflowPipeline(inputtersFlow, outputtersFlow);
        }

        private static DataflowPipeline CreatePipeline(params Action<RatingDataContainer>[] destinations)
        {
            var input = new InputtersFlow(new Func<string, IEnumerable<string>>[] { name => new[] { name } });
            var crawlers = new CrawlersFlow(new Func<string, IAsyncEnumerable<BasicInfo>>[] { Search });
            var appraisers = new AppraisersFlow(new[] { new Funcotype(Rate, typeof(BasicInfo)) });
            var output = new OutputtersFlow(destinations);
            input.LinkTo(crawlers);
            crawlers.LinkTo(appraisers);
            appraisers.LinkTo(output);
            return CreatePipelineWithAllArguments(input, output);
        }

        private static async IAsyncEnumerable<BasicInfo> Search(string name)
        {
            if (name == FirstTitle)
            {
                yield return new BasicInfo(1, name, 12, FirstScore);
                await Task.Yield();
                yield return new BasicInfo(2, SecondTitle, 30, SecondScore);
            }
        }

        private static RatingDataContainer Rate(BasicInfo item)
        {
            return new RatingDataContainer(item, item.VoteAverage, Guid.Empty);
        }

        #endregion
    }
}
