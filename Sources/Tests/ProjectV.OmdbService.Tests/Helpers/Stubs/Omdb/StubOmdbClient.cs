using System;
using System.Threading.Tasks;
using ProjectV.Models.Data;

namespace ProjectV.OmdbService.Tests.Helpers.Stubs.Omdb
{
    internal sealed class StubOmdbClient : IOmdbClient
    {
        public string ApiKey => OmdbFixture.ApiKey;
        public bool UseRottenTomatoesRatings => false;

        public StubOmdbClient()
        {
        }

        public Task<OmdbMovieInfo?> TryGetItemByTitleAsync(string title, bool fullPlot = false)
        {
            return Task.FromResult<OmdbMovieInfo?>(
                new OmdbMovieInfo(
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
                )
            );
        }

        public void Dispose()
        {
        }
    }
}
