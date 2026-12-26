using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Acolyte.Linq;
using ProjectV.Communication;
using ProjectV.Logging;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.TmdbService;
using ProjectV.TmdbService.Models;

namespace ProjectV.Crawlers.Movie.Tmdb
{
    /// <summary>
    /// Provides async version of TMDb crawler.
    /// </summary>
    public sealed class TmdbCrawler : ICrawler, IDisposable, ITagable, ITypeId
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<TmdbCrawler>();

        // The SDK has no cancellation token for image settings. Limit the wait for them once per job.
        private static readonly TimeSpan _configurationTimeout = TimeSpan.FromSeconds(2);

        /// <summary>
        /// Adapter class to make a calls to TMDb API.
        /// </summary>
        private readonly ITmdbClient _tmdbClient;

        /// <summary>
        /// Uses <see cref="HashSet{T}" /> to avoid duplicated data which can produce errors in
        /// further work.
        /// </summary>
        private readonly HashSet<BasicInfo> _searchResults;

        /// <summary>
        /// Synchronization object for lock statement.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Searches share one configuration request until it is canceled.
        /// </summary>
        private Task? _configurationLoad;

        #region ITagable Implementation

        /// <inheritdoc />
        public string Tag { get; } = nameof(TmdbCrawler);

        #endregion

        #region ITypeId Implementation

        /// <inheritdoc />
        public Type TypeId { get; } = typeof(TmdbMovieInfo);

        #endregion


        /// <summary>
        /// Initializes instance according to parameter values.
        /// </summary>
        /// <param name="apiKey">Key to get access to TMDb service.</param>
        /// <param name="maxRetryCount">Maximum retry number to get response from TMDb.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="apiKey" /> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="apiKey" /> presents empty string or contains only whitespaces.
        /// </exception>
        public TmdbCrawler(string apiKey, int maxRetryCount)
        {
            apiKey.ThrowIfNullOrWhiteSpace(nameof(apiKey));

            _tmdbClient = TmdbClientFactory.CreateClient(apiKey, maxRetryCount);
            _searchResults = new HashSet<BasicInfo>();
        }

        #region ICrawler Implemenation

        /// <inheritdoc />
        public async IAsyncEnumerable<BasicInfo> GetResponse(string entityName, bool outputResults)
        {
            await foreach (BasicInfo movie in SearchAsync(entityName, outputResults))
            {
                if (TryAddResult(movie))
                {
                    yield return movie;
                }
            }
        }

        internal async IAsyncEnumerable<BasicInfo> SearchAsync(string entityName, bool outputResults)
        {
            if (!TmdbServiceConfiguration.HasValue)
            {
                Task configurationLoad;
                lock (_syncRoot)
                {
                    if (_configurationLoad is null or { IsCanceled: true })
                    {
                        _configurationLoad = TryLoadServiceConfiguration(outputResults);
                    }

                    configurationLoad = _configurationLoad;
                }

                await configurationLoad;
            }

            TmdbSearchContainer? response = await _tmdbClient.TrySearchMovieAsync(entityName);

            if (response is null || response.Results.IsNullOrEmpty())
            {
                string message = $"{entityName} was not processed.";
                _logger.Warn(message);
                GlobalMessageHandler.OutputMessage(message);

                yield break;
            }

            // Get first search result from response and ignore all the rest.
            TmdbMovieInfo searchResult = response.Results.First();
            if (outputResults)
            {
                GlobalMessageHandler.OutputMessage($"Got {searchResult.Title} from \"{Tag}\".");
            }

            yield return searchResult;
        }

        internal bool TryAddResult(BasicInfo movie)
        {
            lock (_syncRoot)
            {
                return _searchResults.Add(movie);
            }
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

            _tmdbClient.Dispose();

            _disposed = true;
        }

        #endregion

        /// <summary>
        /// Loads the service configuration. The search works without it, so a failed request does
        /// not stop the crawler, and the next crawler tries again.
        /// </summary>
        /// <param name="outputResults">Flag to define need to output.</param>
        private async Task TryLoadServiceConfiguration(bool outputResults)
        {
            try
            {
                TmdbServiceConfiguration.SetServiceConfigurationOnce(
                    await GetServiceConfiguration(outputResults)
                );
            }
            // HttpClient reports its own timeout as a cancellation.
            catch (Exception ex) when (ex is not OperationCanceledException || ex.InnerException is TimeoutException)
            {
                _logger.Warn(ex, "Cannot get TMDb configuration. The search continues without it.");
            }
        }

        /// <summary>
        /// Gets service configuration.
        /// </summary>
        /// <param name="outputResults">Flag to define need to output.</param>
        /// <returns>Transformed configuration of the service.</returns>
        private async Task<TmdbServiceConfigurationInfo> GetServiceConfiguration(
            bool outputResults)
        {
            TmdbServiceConfigurationInfo config = await _tmdbClient.GetConfigAsync().WaitAsync(_configurationTimeout);

            if (outputResults)
            {
                GlobalMessageHandler.OutputMessage("Got TMDb config.");
            }

            return config;
        }
    }
}
