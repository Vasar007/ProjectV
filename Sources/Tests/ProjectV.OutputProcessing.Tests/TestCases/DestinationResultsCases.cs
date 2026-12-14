using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.OutputProcessing.Tests.TestCases
{
    public sealed record DestinationResults(bool FirstSucceeded, bool LastSucceeded, bool ExpectedSuccess);

    internal sealed class DestinationResultsCases : TestCaseSource<DestinationResults>
    {
        public DestinationResultsCases()
        {
        }

        protected override IEnumerable<DestinationResults> GetCases()
        {
            yield return new DestinationResults(FirstSucceeded: true, LastSucceeded: true, ExpectedSuccess: true);
            yield return new DestinationResults(FirstSucceeded: true, LastSucceeded: false, ExpectedSuccess: false);
            yield return new DestinationResults(FirstSucceeded: false, LastSucceeded: true, ExpectedSuccess: false);
            yield return new DestinationResults(FirstSucceeded: false, LastSucceeded: false, ExpectedSuccess: false);
        }
    }
}
