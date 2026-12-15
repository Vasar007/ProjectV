using System;
using System.Collections.Generic;
using ProjectV.SteamService.Models;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record SteamGameDetails(
        string Fixture,
        string Culture,
        int RequiredAge,
        double InitialPrice,
        decimal FinalPrice,
        int DiscountPercent
    )
    {
        public SteamResponseLanguage Language { get; init; } = SteamResponseLanguage.English;
        public DateTime ReleaseDate { get; init; } = new(2012, 8, 21);
    }

    internal sealed class SteamGameDetailsCases : TestCaseSource<SteamGameDetails>
    {
        public static SteamGameDetails PaidGame { get; } = new(
            Fixture: "app-detail-success.json",
            Culture: "en-US",
            RequiredAge: 16,
            InitialPrice: 19.0,
            FinalPrice: 14.25m,
            DiscountPercent: 25
        );

        public SteamGameDetailsCases()
        {
        }

        protected override IEnumerable<SteamGameDetails> GetCases()
        {
            yield return PaidGame;
            var german = PaidGame with
            {
                Fixture = "app-detail-german.json",
                Culture = "de-CH",
                Language = SteamResponseLanguage.German,
                ReleaseDate = new DateTime(2012, 5, 21),
            };
            yield return german;
            yield return german with { Culture = "en-US" };
            yield return PaidGame with
            {
                Fixture = "app-detail-fully-discounted.json",
                FinalPrice = 0m,
                DiscountPercent = 100,
            };
            yield return new SteamGameDetails(
                Fixture: "app-detail-zero-price.json",
                Culture: "ru-RU",
                RequiredAge: 0,
                InitialPrice: 0.0,
                FinalPrice: 0m,
                DiscountPercent: 0
            );
            // The Thai Buddhist calendar reads the English year 2012 as 1469.
            yield return new SteamGameDetails(
                Fixture: "app-detail-free.json",
                Culture: "th-TH",
                RequiredAge: 0,
                InitialPrice: 0.0,
                FinalPrice: 0m,
                DiscountPercent: 0
            );
        }
    }
}
