using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record SteamGameDetails(
        string Fixture,
        int RequiredAge,
        double InitialPrice,
        decimal FinalPrice,
        int DiscountPercent
    );

    internal sealed class SteamGameDetailsCases : TestCaseSource<SteamGameDetails>
    {
        public SteamGameDetailsCases()
        {
        }

        protected override IEnumerable<SteamGameDetails> GetCases()
        {
            yield return new SteamGameDetails(
                Fixture: "app-detail-success.json",
                RequiredAge: 16,
                InitialPrice: 19.0,
                FinalPrice: 14.25m,
                DiscountPercent: 25
            );
            yield return new SteamGameDetails(
                Fixture: "app-detail-zero-price.json",
                RequiredAge: 0,
                InitialPrice: 0.0,
                FinalPrice: 0m,
                DiscountPercent: 0
            );
        }
    }
}
