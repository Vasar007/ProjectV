using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.Logging;
using ProjectV.SteamService;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Storages;

namespace ProjectV.Crawlers.Game.Steam
{
    /// <summary>
    /// Loads the list of Steam apps once for all crawlers that share it and refreshes it later.
    /// </summary>
    internal sealed class SteamCatalog
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<SteamCatalog>();

        private static readonly TimeSpan _maxAge = TimeSpan.FromHours(24);

        /// <summary>
        /// Keeps a long list of titles from repeating a failed refresh for each title.
        /// </summary>
        private static readonly TimeSpan _retryDelay = TimeSpan.FromMinutes(10);

        // The deadline covers the whole catalog, including all pages and retries.
        private static readonly TimeSpan _refreshTimeout = TimeSpan.FromSeconds(30);

        public static SteamCatalog Global { get; } = new(GlobalSteamAppsStorage.Instance, TimeProvider.System);

        private readonly SteamAppsStorage _storage;
        private readonly TimeProvider _timeProvider;
        private readonly object _syncRoot = new();

        private Task? _load;
        private DateTimeOffset _nextLoad;


        public SteamCatalog(SteamAppsStorage storage, TimeProvider timeProvider)
        {
            _storage = storage.ThrowIfNull(nameof(storage));
            _timeProvider = timeProvider.ThrowIfNull(nameof(timeProvider));
        }

        /// <summary>
        /// Finds the app ID by name and loads the catalog first if it is missing or too old.
        /// </summary>
        /// <param name="client">Client of the caller. Another job can dispose its own client.</param>
        /// <param name="name">Name of the app.</param>
        /// <returns>App ID or <c>null</c> if the catalog has no such name.</returns>
        public async Task<int?> TryGetAppIdAsync(ISteamApiClient client, string name)
        {
            Task load;
            lock (_syncRoot)
            {
                if (!_storage.IsEmpty && _timeProvider.GetUtcNow() < _nextLoad)
                {
                    return _storage.TryGetAppIdByName(name);
                }

                // Every waiter observes the same failure. A later search can start a new load.
                load = _load ??= LoadAsync(client);
            }

            try
            {
                await load;
            }
            finally
            {
                lock (_syncRoot)
                {
                    if (_load == load)
                    {
                        _load = null;
                    }
                }
            }

            return _storage.TryGetAppIdByName(name);
        }

        private async Task LoadAsync(ISteamApiClient client)
        {
            bool refresh = !_storage.IsEmpty;
            using var timeout = refresh ? new CancellationTokenSource(_refreshTimeout, _timeProvider) : null;
            TimeSpan delay;
            try
            {
                SteamBriefInfoContainer steamApps = await client.GetAppListAsync(timeout?.Token ?? default);
                if (!steamApps.Results.Any(app => !string.IsNullOrWhiteSpace(app.Name)))
                {
                    throw new InvalidDataException("Steam returned no usable app names.");
                }

                _storage.FillStorage(steamApps);
                delay = _maxAge;
            }
            catch (Exception ex) when (refresh)
            {
                _logger.Warn(ex, "Cannot refresh the Steam catalog. The search uses the previous one.");
                delay = _retryDelay;
            }

            lock (_syncRoot)
            {
                _nextLoad = _timeProvider.GetUtcNow() + delay;
            }
        }
    }
}
