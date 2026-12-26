using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record UnsupportedAge(string Name, string? Age);

    internal sealed class UnsupportedAgeCases : TestCaseSource<UnsupportedAge>
    {
        public UnsupportedAgeCases()
        {
        }

        protected override IEnumerable<UnsupportedAge> GetCases()
        {
            yield return new UnsupportedAge("Age with a plus sign", "17+");
            yield return new UnsupportedAge("Empty text", string.Empty);
            yield return new UnsupportedAge("Null age", null);
        }
    }
}
