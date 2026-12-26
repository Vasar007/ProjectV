using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.DataPipeline.Tests.Helpers;
using ProjectV.Models.Internal;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class DataflowPipelineTests
    {
        private static readonly RatingSample First = new(
            "Orbit",
            7.5,
            Guid.Parse("df1386a9-6d3c-4c54-9826-d9e9d8597b18")
        );
        private static readonly RatingSample Second = new(
            First.Title + " II",
            8.25,
            Guid.Parse("5b0713b7-981c-42d2-9720-29673ac5f8ee")
        );
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public DataflowPipelineTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_RejectsMissingEndpoints()
        {
            // Arrange.
            var input = PipelineFixture.EmptyInput;
            var output = PipelineFixture.EmptyOutput;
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
            var fixture = new PipelineFixture(First, Second, destinationCount: 2);

            // Act.
            await fixture.Pipeline.Execute(First.Title).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            fixture.SearchQueries.Should().Equal(First.Title);
            fixture.RatedMatches.Should().BeEquivalentTo(new[] { fixture.FirstMatch, fixture.SecondMatch });
            AssertRatings(fixture, fixture.Destinations[0], "first");
            AssertRatings(fixture, fixture.Destinations[1], "second");
            AssertRatings(fixture, fixture.Pipeline.OutputtersFlow.Results, nameof(OutputtersFlow.Results));
        }

        [Fact]
        public async Task Execute_WithoutDestinations_CollectsRatingsAndFinishes()
        {
            // Arrange.
            var fixture = new PipelineFixture(First, Second, destinationCount: 0);

            // Act.
            await fixture.Pipeline.Execute(First.Title).WaitAsync(Timeout);

            // Assert.
            AssertRatings(fixture, fixture.Pipeline.OutputtersFlow.Results, nameof(OutputtersFlow.Results));
        }

        [Fact]
        public async Task Execute_CompletesWithoutPublishingARatingWhenTheCrawlerFindsNothing()
        {
            // Arrange.
            const string unknownTitle = "Unknown";
            var fixture = new PipelineFixture(First, Second, destinationCount: 1);

            // Act.
            await fixture.Pipeline.Execute(unknownTitle).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            fixture.SearchQueries.Should().Equal(unknownTitle);
            fixture.RatedMatches.Should().BeEmpty();
            fixture.Destinations[0].Should().BeEmpty();
            fixture.Pipeline.OutputtersFlow.Results.Should().BeEmpty();
        }

        [Fact]
        public Task Execute_WhenTitlesArriveAfterAFailedSearch_EndsWithAnError()
        {
            return AssertFailedPipeline(FailureScenario.Search);
        }

        [Fact]
        public Task Execute_WhenTitlesArriveAfterAFailedScore_EndsWithAnError()
        {
            return AssertFailedPipeline(FailureScenario.Score);
        }

        [Fact]
        public Task Execute_WhenAnotherInputFailsBeforeTheTitlesArrive_EndsWithAnError()
        {
            return AssertFailedPipeline(FailureScenario.SecondInput);
        }

        [Fact]
        public Task Execute_WhenAnotherScoreFailsBeforeTheRatingArrives_EndsWithAnError()
        {
            return AssertFailedPipeline(FailureScenario.SecondScore);
        }

        #endregion

        #region Helper Methods

        private static async Task AssertFailedPipeline(FailureScenario scenario)
        {
            // Arrange.
            var fixture = new FailedSearchFixture(Timeout, scenario);

            // Act.
            var processing = fixture.Pipeline.Execute(First.Title);
            await Task.WhenAny(processing).WaitAsync(Timeout);

            // Assert.
            fixture.Failed.Should().BeTrue();
            fixture.SentLateData.Should().BeTrue();
            processing.IsFaulted.Should().BeTrue();
        }

        private static DataflowPipeline CreatePipelineWithAllArguments(
            InputtersFlow inputtersFlow,
            OutputtersFlow outputtersFlow
        )
        {
            return new DataflowPipeline(inputtersFlow, outputtersFlow);
        }

        private static void AssertRatings(
            PipelineFixture fixture,
            IEnumerable<RatingDataContainer> ratings,
            string destination
        )
        {
            using var scope = new AssertionScope(destination);
            var actual = ratings.ToArray();
            var scores = actual.Select(r => new RatingSample(r.DataHandler.Title, r.RatingValue, r.RatingId));
            scores.Should().BeEquivalentTo(new[] { First, Second });
            actual.Should().Contain(rating => ReferenceEquals(rating.DataHandler, fixture.FirstMatch));
            actual.Should().Contain(rating => ReferenceEquals(rating.DataHandler, fixture.SecondMatch));
        }

        #endregion
    }
}
