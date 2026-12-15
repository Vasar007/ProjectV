using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.DataPipeline.Tests.Helpers;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using Xunit;

namespace ProjectV.DataPipeline.Tests
{
    [Trait("Category", "Integration")]
    public sealed class AppraisersFlowTests
    {
        private const double FirstScore = 7.5;
        private const double SecondScore = 8.25;
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly AppraisersFlowFixture _fixture = new();

        public AppraisersFlowTests()
        {
        }

        [Fact]
        public async Task ProcessAsync_BaseItemDoesNotReachDerivedAppraiser()
        {
            // Arrange.
            var flow = new AppraisersFlow([_fixture.CreateAppraiser<TmdbMovieInfo>(FirstScore)]);
            using var output = new FlowOutput<RatingDataContainer>(flow.OutputBlock);

            // Act.
            var ratings = await output.CollectAsync(flow.ProcessAsync([_fixture.Basic]), Timeout);

            // Assert.
            _fixture.RatedItems.Should().BeEmpty();
            ratings.Should().BeEmpty();
        }

        [Fact]
        public async Task ProcessAsync_DerivedItemReachesEveryCompatibleAppraiser()
        {
            // Arrange.
            const double generalScore = 5.25;
            var flow = new AppraisersFlow(
                [
                    _fixture.CreateAppraiser<BasicInfo>(generalScore),
                    _fixture.CreateAppraiser<TmdbMovieInfo>(FirstScore),
                    _fixture.CreateAppraiser<TmdbMovieInfo>(SecondScore),
                ]
            );
            using var output = new FlowOutput<RatingDataContainer>(flow.OutputBlock);

            // Act.
            var ratings = await output.CollectAsync(flow.ProcessAsync([_fixture.Tmdb]), Timeout);

            // Assert.
            var scores = ratings.Select(rating => rating.RatingValue);
            scores.Should().BeEquivalentTo(new[] { generalScore, FirstScore, SecondScore });
            ratings.Should().OnlyContain(rating => ReferenceEquals(rating.DataHandler, _fixture.Tmdb));
        }

        [Fact]
        public async Task ProcessAsync_UnmatchedMovieDoesNotBlockLaterMatch()
        {
            // Arrange.
            var flow = new AppraisersFlow([_fixture.CreateAppraiser<TmdbMovieInfo>(FirstScore)]);
            using var output = new FlowOutput<RatingDataContainer>(flow.OutputBlock);

            // Act.
            var ratings = await output.CollectAsync(flow.ProcessAsync([_fixture.Omdb, _fixture.Tmdb]), Timeout);

            // Assert.
            _fixture.RatedItems.Should().ContainSingle().Which.Should().BeSameAs(_fixture.Tmdb);
            var rating = ratings.Should().ContainSingle().Which;
            rating.DataHandler.Should().BeSameAs(_fixture.Tmdb);
            rating.RatingValue.Should().Be(FirstScore);
        }

        [Fact]
        public async Task ProcessAsync_NoAppraisersCompletesWithoutRatings()
        {
            // Arrange.
            var flow = new AppraisersFlow([]);
            using var output = new FlowOutput<RatingDataContainer>(flow.OutputBlock);

            // Act.
            var ratings = await output.CollectAsync(flow.ProcessAsync([_fixture.Tmdb]), Timeout);

            // Assert.
            ratings.Should().BeEmpty();
        }
    }
}
