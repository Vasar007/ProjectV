using System;
using System.Collections.Concurrent;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Appraisers.Tests.Helpers.Stubs.Appraisals
{
    internal sealed class RecordingAppraiser : IAppraiser
    {
        internal readonly record struct AppraisalCall(bool OutputResults, RatingDataContainer Rating);

        public string Tag => nameof(RecordingAppraiser);

        public Type TypeId => typeof(BasicInfo);

        public string RatingName => "Test rating";

        public ConcurrentBag<AppraisalCall> Calls { get; } = new();

        public RecordingAppraiser()
        {
        }

        public RatingDataContainer GetRatings(BasicInfo entityInfo, bool outputResults)
        {
            var rating = new RatingDataContainer(entityInfo, entityInfo.VoteCount, Guid.Empty);
            Calls.Add(new AppraisalCall(outputResults, rating));
            return rating;
        }
    }
}
