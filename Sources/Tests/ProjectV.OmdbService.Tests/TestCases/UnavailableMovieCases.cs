using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.OmdbService.Tests.TestCases
{
    internal sealed class UnavailableMovieCases : TestCaseSource<string>
    {
        public UnavailableMovieCases()
        {
        }

        protected override IEnumerable<string> GetCases()
        {
            yield return "movie-no-votes.json";
            yield return "movie-no-rating.json";
            yield return "movie-no-date.json";
        }
    }
}
