using System.Collections.Generic;
using ProjectV.Tests.Cases;
using static ProjectV.Appraisers.Tests.TestCases.NormalizationSamples;

namespace ProjectV.Appraisers.Tests.TestCases
{
    public sealed record NormalizedRating(int Votes, double Average, double ExpectedRating);

    internal sealed class NormalizedRatingCases : TestCaseSource<NormalizedRating>
    {
        public NormalizedRatingCases()
        {
        }

        protected override IEnumerable<NormalizedRating> GetCases()
        {
            yield return new NormalizedRating(Votes: MinVotes, Average: MinAverage, ExpectedRating: 0.0);
            yield return new NormalizedRating(Votes: MaxVotes, Average: MaxAverage, ExpectedRating: 2.0);
            yield return new NormalizedRating(Votes: SampleVotes, Average: 6.5, ExpectedRating: 0.875);
        }
    }
}
