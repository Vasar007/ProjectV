using System;
using System.Collections.Concurrent;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.DataPipeline.Tests.Helpers
{
    internal sealed class AppraisersFlowFixture
    {
        public ConcurrentBag<BasicInfo> RatedItems { get; } = new();
        public BasicInfo Basic { get; } = new(1, "Orbit", 12, 4.5);
        public OmdbMovieInfo Omdb { get; } = new(2, "Moon", 20, 6, "Space", DateTime.UnixEpoch, 70, "PG", [], "moon.jpg");
        public TmdbMovieInfo Tmdb { get; } = new(3, "Sun", 30, 9, "Stars", DateTime.UnixEpoch, 8, false, [], "sun.jpg");

        public Funcotype CreateAppraiser<T>(double score) where T : BasicInfo
        {
            RatingDataContainer Rate(BasicInfo item)
            {
                RatedItems.Add(item);
                return new RatingDataContainer(item, score, Guid.Empty);
            }

            return new Funcotype(Rate, typeof(T));
        }
    }
}
