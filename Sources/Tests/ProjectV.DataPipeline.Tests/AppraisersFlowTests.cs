using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using AwesomeAssertions;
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

        private readonly ConcurrentBag<BasicInfo> _ratedItems = new();
        private readonly BasicInfo _basic;
        private readonly OmdbMovieInfo _omdb;
        private readonly TmdbMovieInfo _tmdb;

        public AppraisersFlowTests()
        {
            _basic = new BasicInfo(1, "Orbit", 12, 4.5);
            _omdb = new OmdbMovieInfo(2, "Moon", 20, 6, "Space", DateTime.UnixEpoch, 70, "PG", [], "moon.jpg");
            _tmdb = new TmdbMovieInfo(3, "Sun", 30, 9, "Stars", DateTime.UnixEpoch, 8, false, [], "sun.jpg");
        }

        [Fact]
        public async Task ProcessAsync_BaseItemDoesNotReachDerivedAppraiser()
        {
            // Arrange.
            var flow = new AppraisersFlow([CreateAppraiser<TmdbMovieInfo>(FirstScore)]);

            // Act.
            var ratings = await ProcessAsync(flow, [_basic]);

            // Assert.
            _ratedItems.Should().BeEmpty();
            ratings.Should().BeEmpty();
        }

        [Fact]
        public async Task ProcessAsync_DerivedItemReachesEveryCompatibleAppraiser()
        {
            // Arrange.
            const double generalScore = 5.25;
            var flow = new AppraisersFlow(
                [
                    CreateAppraiser<BasicInfo>(generalScore),
                    CreateAppraiser<TmdbMovieInfo>(FirstScore),
                    CreateAppraiser<TmdbMovieInfo>(SecondScore),
                ]
            );

            // Act.
            var ratings = await ProcessAsync(flow, [_tmdb]);

            // Assert.
            var scores = ratings.Select(rating => rating.RatingValue);
            scores.Should().BeEquivalentTo(new[] { generalScore, FirstScore, SecondScore });
            ratings.Should().OnlyContain(rating => ReferenceEquals(rating.DataHandler, _tmdb));
        }

        [Fact]
        public async Task ProcessAsync_UnmatchedMovieDoesNotBlockLaterMatch()
        {
            // Arrange.
            var flow = new AppraisersFlow([CreateAppraiser<TmdbMovieInfo>(FirstScore)]);

            // Act.
            var ratings = await ProcessAsync(flow, [_omdb, _tmdb]);

            // Assert.
            _ratedItems.Should().ContainSingle().Which.Should().BeSameAs(_tmdb);
            var rating = ratings.Should().ContainSingle().Which;
            rating.DataHandler.Should().BeSameAs(_tmdb);
            rating.RatingValue.Should().Be(FirstScore);
        }

        [Fact]
        public async Task ProcessAsync_NoAppraisersCompletesWithoutRatings()
        {
            // Arrange.
            var flow = new AppraisersFlow([]);

            // Act.
            var ratings = await ProcessAsync(flow, [_tmdb]);

            // Assert.
            ratings.Should().BeEmpty();
        }

        #region Helper Methods

        private Funcotype CreateAppraiser<T>(double score) where T : BasicInfo
        {
            RatingDataContainer Rate(BasicInfo item)
            {
                _ratedItems.Add(item);
                return new RatingDataContainer(item, score, Guid.Empty);
            }

            return new Funcotype(Rate, typeof(T));
        }

        private static async Task<List<RatingDataContainer>> ProcessAsync(AppraisersFlow flow, BasicInfo[] items)
        {
            var ratings = new List<RatingDataContainer>();
            var sink = new ActionBlock<RatingDataContainer>(ratings.Add);
            flow.OutputBlock.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
            await Task.WhenAll(flow.ProcessAsync(items), sink.Completion).WaitAsync(Timeout);
            return ratings;
        }

        #endregion
    }
}
