using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.OmdbService.Tests.TestCases
{
    public sealed record MovieCulture(string Culture, string Title, string Fixture, int VoteCount, int Metascore);

    internal sealed class MovieCultureCases : TestCaseSource<MovieCulture>
    {
        public static MovieCulture Grouped { get; } = new(
            Culture: "",
            Title: "Synthetic Movie",
            Fixture: "movie-by-title-success.json",
            VoteCount: 9876,
            Metascore: 75
        );

        public MovieCultureCases()
        {
        }

        protected override IEnumerable<MovieCulture> GetCases()
        {
            yield return Grouped;
            yield return Grouped with { Culture = "de-DE" };
            yield return Grouped with { Culture = "th-TH" };
            yield return Grouped with
            {
                Culture = "de-DE",
                Fixture = "movie-plain-votes.json",
                VoteCount = 123,
                Metascore = 0,
            };
        }
    }
}
