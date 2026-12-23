using System;
using System.Collections.Generic;
using System.Threading;
using Acolyte.Assertions;
using ProjectV.Communication;
using ProjectV.Logging;
using ProjectV.Models.Data;
using ProjectV.SteamService;
using ProjectV.SteamService.Models;

namespace ProjectV.Crawlers.Game.Steam
{
    /// <summary>
    /// Provides async version of Steam crawler.
    /// </summary>
    public sealed class SteamCrawler : ICrawler, IDisposable, ITagable, ITypeId
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<SteamCrawler>();

        /// <summary>
        /// Adapter class to make a calls to Steam API.
        /// </summary>
        private readonly ISteamApiClient _steamApiClient;
        private readonly SteamCatalog _catalog;

        /// <summary>
        /// Uses <see cref="HashSet{T}" /> to avoid duplicated data which can produce errors in
        /// further work.
        /// </summary>
        private readonly HashSet<BasicInfo> _searchResults;

        /// <summary>
        /// Lets one search at a time request a game, because Steam limits the request rate, and
        /// guards the search results.
        /// </summary>
        private readonly SemaphoreSlim _requestLock = new(1, 1);

        #region ITagable Implementation

        /// <inheritdoc />
        public string Tag { get; } = nameof(SteamCrawler);

        #endregion

        #region ITypeId Implementation

        /// <inheritdoc />
        public Type TypeId { get; } = typeof(SteamGameInfo);

        #endregion


        /// <summary>
        /// Initializes instance according to parameter values.
        /// </summary>
        /// <param name="apiKey">Key to get access to Steam service.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="apiKey" /> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="apiKey" /> presents empty strings or contains only whitespaces.
        /// </exception>
        public SteamCrawler(string apiKey)
            : this(SteamApiClientFactory.CreateClient(apiKey), SteamCatalog.Global)
        {
        }

        internal SteamCrawler(ISteamApiClient steamApiClient, SteamCatalog catalog)
        {
            _steamApiClient = steamApiClient.ThrowIfNull(nameof(steamApiClient));
            _catalog = catalog.ThrowIfNull(nameof(catalog));
            _searchResults = new HashSet<BasicInfo>();
        }

        #region ICrawler Implementation

        /// <inheritdoc />
        public async IAsyncEnumerable<BasicInfo> GetResponse(string entityName, bool outputResults)
        {
            int? appId = await _catalog.TryGetAppIdAsync(_steamApiClient, entityName);

            if (!appId.HasValue)
            {
                string message = $"{entityName} was not find in Steam responses storage.";
                _logger.Warn(message);
                GlobalMessageHandler.OutputMessage(message);

                yield break;
            }

            SteamGameInfo? response;
            bool isNew;
            await _requestLock.WaitAsync();
            try
            {
                response = await _steamApiClient.TryGetSteamAppAsync(
                    appId.Value, SteamCountryCode.Russia, SteamResponseLanguage.English
                );
                isNew = response is not null && _searchResults.Add(response);
            }
            finally
            {
                _requestLock.Release();
            }

            if (response is null)
            {
                string message = $"{entityName} was not processed.";
                _logger.Warn(message);
                GlobalMessageHandler.OutputMessage(message);

                yield break;
            }

            if (outputResults)
            {
                GlobalMessageHandler.OutputMessage($"Got {response} from \"{Tag}\".");
            }

            if (isNew)
            {
                yield return response;
            }

            yield break;
        }

        #endregion

        #region IDisposable Implementation

        /// <summary>
        /// Boolean flag used to show that object has already been disposed.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Releases resources of TMDb client.
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;

            _steamApiClient.Dispose();

            _disposed = true;
        }

        #endregion
    }
}
