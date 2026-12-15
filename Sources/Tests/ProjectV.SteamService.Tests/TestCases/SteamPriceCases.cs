using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record SteamPrice(int Cents, decimal ExpectedPrice, string Culture);

    internal sealed class SteamPriceCases : TestCaseSource<SteamPrice>
    {
        public SteamPriceCases()
        {
        }

        protected override IEnumerable<SteamPrice> GetCases()
        {
            yield return new SteamPrice(1, 0.01m, "en-US");
            yield return new SteamPrice(9, 0.09m, "de-DE");
            yield return new SteamPrice(10, 0.10m, "en-US");
        }
    }
}
