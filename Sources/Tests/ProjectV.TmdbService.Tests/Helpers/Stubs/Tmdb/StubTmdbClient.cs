using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.TmdbService.Models;

namespace ProjectV.TmdbService.Tests.Helpers.Stubs.Tmdb
{
    internal sealed class StubTmdbClient : ITmdbClient
    {
        private readonly Exception? _configurationFailure;
        private readonly TimeSpan _configurationDelay;
        private int _configurationRequests;

        public int ConfigurationRequests => _configurationRequests;
        public Task<TmdbServiceConfigurationInfo>? FirstConfiguration { get; init; }

        public int MaxRetryCount { get; set; }
        public bool ThrowApiExceptions { get; set; }
        public bool HasConfig => false;
        public string DefaultLanguage { get; set; } = string.Empty;
        public string DefaultCountry { get; set; } = string.Empty;
        public TmdbServiceConfigurationInfo Config => throw new NotSupportedException();
        public string ApiKey => TmdbFixture.ApiKey;
        public IWebProxy WebProxy => throw new NotSupportedException();

        public StubTmdbClient(Exception? configurationFailure = null, TimeSpan configurationDelay = default)
        {
            _configurationFailure = configurationFailure;
            _configurationDelay = configurationDelay;
        }

        public Task<TmdbSearchContainer?> TrySearchMovieAsync(
            string query,
            int page = 0,
            bool includeAdult = false,
            int year = 0,
            string? region = null,
            int primaryReleaseYear = 0,
            CancellationToken cancellationToken = default
        )
        {
            var movie = new TmdbMovieInfo(
                thingId: query.GetHashCode(StringComparison.Ordinal),
                title: query,
                voteCount: 100,
                voteAverage: 7.5,
                overview: string.Empty,
                releaseDate: new DateTime(2020, 1, 15),
                popularity: 12.5,
                adult: false,
                genreIds: [],
                posterPath: string.Empty
            );
            return Task.FromResult<TmdbSearchContainer?>(new TmdbSearchContainer(1, [movie], 1, 1));
        }

        public Task<TmdbServiceConfigurationInfo> GetConfigAsync()
        {
            if (Interlocked.Increment(ref _configurationRequests) == 1 && FirstConfiguration is not null)
            {
                return FirstConfiguration;
            }

            // The caller has no task yet, so the other searches arrive before it can store one.
            Thread.Sleep(_configurationDelay);
            return _configurationFailure is null
                ? Task.FromResult(new TmdbServiceConfigurationInfo(string.Empty, string.Empty, [], []))
                : Task.FromException<TmdbServiceConfigurationInfo>(_configurationFailure);
        }

        public void Dispose()
        {
        }
    }
}
