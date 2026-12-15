using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record MissingSteamDetail(string Field, string? Parent = null);

    internal sealed class MissingSteamDetailCases : TestCaseSource<MissingSteamDetail>
    {
        public MissingSteamDetailCases()
        {
        }

        protected override IEnumerable<MissingSteamDetail> GetCases()
        {
            yield return new MissingSteamDetail("final", Parent: "price_overview");
            yield return new MissingSteamDetail("name");
            yield return new MissingSteamDetail("date", Parent: "release_date");
            yield return new MissingSteamDetail("short_description");
            yield return new MissingSteamDetail("genres");
            yield return new MissingSteamDetail("header_image");
        }
    }
}
