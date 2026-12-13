using System;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Appraisers.Tests.Helpers.Stubs.Appraisals
{
    internal sealed class RecordingAppraiser : IAppraiser
    {
        public string Tag => nameof(RecordingAppraiser);

        public Type TypeId => typeof(BasicInfo);

        public string RatingName => "Test rating";

        public bool? OutputResults { get; private set; }

        public RecordingAppraiser()
        {
        }

        public RatingDataContainer GetRatings(BasicInfo entityInfo, bool outputResults)
        {
            OutputResults = outputResults;
            return new RatingDataContainer(entityInfo, entityInfo.VoteCount, Guid.Empty);
        }
    }
}
