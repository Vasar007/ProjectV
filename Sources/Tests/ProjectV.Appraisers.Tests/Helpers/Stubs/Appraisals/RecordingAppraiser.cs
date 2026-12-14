using System;
using System.Collections.Concurrent;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Appraisers.Tests.Helpers.Stubs.Appraisals
{
    internal sealed class RecordingAppraiser : IAppraiser
    {
        public string Tag => nameof(RecordingAppraiser);

        public Type TypeId => typeof(BasicInfo);

        public string RatingName => "Test rating";

        public ConcurrentBag<(bool OutputResults, RatingDataContainer Rating)> Calls { get; } = new();

        public RecordingAppraiser()
        {
        }

        public RatingDataContainer GetRatings(BasicInfo entityInfo, bool outputResults)
        {
            var rating = new RatingDataContainer(entityInfo, entityInfo.VoteCount, Guid.Empty);
            Calls.Add((outputResults, rating));
            return rating;
        }
    }
}
