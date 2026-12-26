using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.OmdbService.Tests.TestCases
{
    internal sealed class ReservedTitleCases : TestCaseSource<string>
    {
        public ReservedTitleCases()
        {
        }

        protected override IEnumerable<string> GetCases()
        {
            yield return "Ratchet & Clank";
            yield return "#Alive";
            yield return "Romeo + Juliet";
            yield return "Literal%20Text";
        }
    }
}
