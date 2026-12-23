using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.Models.Data;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers.Stubs.Steam
{
    internal sealed class StubSteamApiClient : ISteamApiClient
    {
        private readonly IReadOnlyList<string> _titles;
        private int _activeRequests;
        private int _overlaps;

        public string ApiKey => CatalogResponse.ApiKey;
        public int Overlaps => _overlaps;

        // The app ID is the index of the title.
        public StubSteamApiClient(IReadOnlyList<string> titles)
        {
            _titles = titles;
        }

        public Task<SteamBriefInfoContainer> GetAppListAsync(CancellationToken token = default)
        {
            var apps = _titles.Select((title, index) => new SteamBriefInfo(index, title)).ToList();
            return Task.FromResult(new SteamBriefInfoContainer(apps));
        }

        public async Task<SteamGameInfo?> TryGetSteamAppAsync(
            int appId,
            SteamCountryCode countryCode,
            SteamResponseLanguage language,
            CancellationToken token = default
        )
        {
            if (Interlocked.Increment(ref _activeRequests) > 1)
            {
                Interlocked.Increment(ref _overlaps);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(1), token);
            Interlocked.Decrement(ref _activeRequests);
            return new SteamGameInfo(
                thingId: appId,
                title: _titles[appId],
                voteCount: 0,
                voteAverage: 14.25,
                overview: string.Empty,
                releaseDate: new DateTime(2020, 1, 15),
                price: 14.25m,
                requiredAge: 0,
                genreIds: [],
                posterPath: string.Empty
            );
        }

        public void Dispose()
        {
        }
    }
}
