using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.Core.Tests.TestCases
{
    internal sealed class DriveCsvNameCases : TestCaseSource<string>
    {
        public DriveCsvNameCases()
        {
        }

        protected override IEnumerable<string> GetCases()
        {
            yield return "Ratings";
            yield return "Ratings.data";
        }
    }
}
