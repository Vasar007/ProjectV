using System.Collections.Generic;
using Newtonsoft.Json;
using ProjectV.Tests.Cases;

namespace ProjectV.Common.Tests.TestCases
{
    public sealed record BasicInfoRoundTrip(
        Formatting Formatting,
        int ThingId,
        string Title,
        int VoteCount,
        double VoteAverage
    );

    internal sealed class BasicInfoRoundTripCases : TestCaseSource<BasicInfoRoundTrip>
    {
        public BasicInfoRoundTripCases()
        {
        }

        protected override IEnumerable<BasicInfoRoundTrip> GetCases()
        {
            var sample = new BasicInfoRoundTrip(
                Formatting: Formatting.None,
                ThingId: 42,
                Title: "Arrival \"Ω\"",
                VoteCount: 100,
                VoteAverage: 8.125
            );
            yield return sample;
            yield return sample with { Formatting = Formatting.Indented };
            yield return new BasicInfoRoundTrip(
                Formatting: Formatting.Indented,
                ThingId: 0,
                Title: "",
                VoteCount: 0,
                VoteAverage: 0.0
            );
        }
    }
}
