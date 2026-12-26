using System;
using System.Threading.Tasks;
using ProjectV.Models.Data;
using ProjectV.Tests.Searches;

namespace ProjectV.OmdbService.Tests.Helpers.Stubs.Omdb
{
    internal sealed class StubOmdbClient : IOmdbClient
    {
        private readonly HeldSearches? _searches;

        public string ApiKey => OmdbFixture.ApiKey;
        public bool UseRottenTomatoesRatings => false;

        public StubOmdbClient(HeldSearches? searches = null)
        {
            _searches = searches;
        }

        public async Task<OmdbMovieInfo?> TryGetItemByTitleAsync(string title, bool fullPlot = false)
        {
            if (_searches is not null)
            {
                title = await _searches.HoldAsync(title);
                if (!_searches.ReturnMatches) return null;
            }

            return new OmdbMovieInfo(
                thingId: title.GetHashCode(StringComparison.Ordinal),
                title: title,
                voteCount: 100,
                voteAverage: 7.5,
                overview: string.Empty,
                releaseDate: new DateTime(2020, 1, 15),
                metascore: 75,
                rated: string.Empty,
                genreIds: [],
                posterPath: string.Empty
            );
        }

        public void Dispose()
        {
        }
    }
}
