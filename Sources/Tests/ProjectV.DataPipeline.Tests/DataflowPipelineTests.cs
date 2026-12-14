using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class DataflowPipelineTests
    {
        private readonly record struct RatingSnapshot(string Title, double Score, Guid RatingId);

        private const string FirstTitle = "Orbit";
        private const string SecondTitle = FirstTitle + " II";
        private const double FirstScore = 7.5;
        private const double SecondScore = 8.25;

        private static readonly Guid FirstRatingId = Guid.Parse("df1386a9-6d3c-4c54-9826-d9e9d8597b18");
        private static readonly Guid SecondRatingId = Guid.Parse("5b0713b7-981c-42d2-9720-29673ac5f8ee");
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly BasicInfo _firstMatch;
        private readonly BasicInfo _secondMatch;
        private readonly ConcurrentBag<string> _searchQueries = new();
        private readonly ConcurrentBag<BasicInfo> _ratedMatches = new();

        public DataflowPipelineTests()
        {
            _firstMatch = new BasicInfo(1, FirstTitle, 12, voteAverage: 8.7);
            _secondMatch = new BasicInfo(2, SecondTitle, 30, voteAverage: 6.25);
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_RejectsMissingEndpoints()
        {
            // Arrange.
            var input = new InputtersFlow(Array.Empty<Func<string, IEnumerable<string>>>());
            var output = new OutputtersFlow(Array.Empty<Action<RatingDataContainer>>());
            var cases = new List<NullArgumentCase>
            {
                new(() => CreatePipelineWithAllArguments(inputtersFlow: null!, outputtersFlow: output), "inputtersFlow"),
                new(() => CreatePipelineWithAllArguments(inputtersFlow: input, outputtersFlow: null!), "outputtersFlow"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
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
            var pipeline = CreatePipeline([first.Add, second.Add]);

            // Act.
            await pipeline.Execute(FirstTitle).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            _searchQueries.Should().Equal(FirstTitle);
            _ratedMatches.Should().BeEquivalentTo(new[] { _firstMatch, _secondMatch });
            AssertRatings(first, nameof(first));
            AssertRatings(second, nameof(second));
            AssertRatings(pipeline.OutputtersFlow.Results, nameof(OutputtersFlow.Results));
        }

        [Fact]
        public async Task Execute_CompletesWithoutPublishingARatingWhenTheCrawlerFindsNothing()
        {
            // Arrange.
            const string unknownTitle = "Unknown";
            var received = new ConcurrentBag<RatingDataContainer>();
            var pipeline = CreatePipeline([received.Add]);

            // Act.
            await pipeline.Execute(unknownTitle).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            _searchQueries.Should().Equal(unknownTitle);
            _ratedMatches.Should().BeEmpty();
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

        private DataflowPipeline CreatePipeline(Action<RatingDataContainer>[] destinations)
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

        private async IAsyncEnumerable<BasicInfo> Search(string name)
        {
            _searchQueries.Add(name);
            if (name == FirstTitle)
            {
                yield return _firstMatch;
                await Task.Yield();
                yield return _secondMatch;
            }
        }

        private RatingDataContainer Rate(BasicInfo item)
        {
            _ratedMatches.Add(item);
            return item.Title == FirstTitle
                ? new RatingDataContainer(item, FirstScore, FirstRatingId)
                : new RatingDataContainer(item, SecondScore, SecondRatingId);
        }

        private void AssertRatings(IEnumerable<RatingDataContainer> ratings, string destination)
        {
            using var scope = new AssertionScope(destination);
            var actual = ratings.ToArray();
            var scores = actual.Select(r => new RatingSnapshot(r.DataHandler.Title, r.RatingValue, r.RatingId));
            var expected = new[]
            {
                new RatingSnapshot(FirstTitle, FirstScore, FirstRatingId),
                new RatingSnapshot(SecondTitle, SecondScore, SecondRatingId),
            };
            scores.Should().BeEquivalentTo(expected);
            actual.Should().Contain(rating => ReferenceEquals(rating.DataHandler, _firstMatch));
            actual.Should().Contain(rating => ReferenceEquals(rating.DataHandler, _secondMatch));
        }

        #endregion
    }
}
