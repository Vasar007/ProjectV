using System.Collections.Generic;
using ProjectV.Tests.Cases;
using static ProjectV.Appraisers.Tests.TestCases.NormalizationSamples;

namespace ProjectV.Appraisers.Tests.TestCases
{
    public sealed record ConstantFieldRange(int LowVotes, double LowAverage, int HighVotes, double HighAverage);

    internal sealed class ConstantFieldRangeCases : TestCaseSource<ConstantFieldRange>
    {
        public ConstantFieldRangeCases()
        {
        }

        protected override IEnumerable<ConstantFieldRange> GetCases()
        {
            yield return new ConstantFieldRange(
                LowVotes: SampleVotes,
                LowAverage: MinAverage,
                HighVotes: SampleVotes,
                HighAverage: MaxAverage
            );
            yield return new ConstantFieldRange(
                LowVotes: MinVotes,
                LowAverage: SampleAverage,
                HighVotes: MaxVotes,
                HighAverage: SampleAverage
            );
        }
    }
}
