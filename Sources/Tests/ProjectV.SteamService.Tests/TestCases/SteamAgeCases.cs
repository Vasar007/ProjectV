using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record SteamAge(string Name, string? Age, int ExpectedAge);

    internal sealed class SteamAgeCases : TestCaseSource<SteamAge>
    {
        public SteamAgeCases()
        {
        }

        protected override IEnumerable<SteamAge> GetCases()
        {
            yield return new SteamAge("Number in text", "18", 18);
            yield return new SteamAge("Age with a plus sign", "17+", 17);
            yield return new SteamAge("Empty text", string.Empty, 0);
            yield return new SteamAge("Null age", null, 0);
        }
    }
}
