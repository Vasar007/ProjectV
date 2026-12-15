using System;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.Logging;
using ProjectV.Models.Data;
using ProjectV.SteamService.Mappers;
using ProjectV.SteamService.Models;
using SteamWebApiLib;
using SteamWebApiLib.Models.AppDetails;

namespace ProjectV.SteamService
{
    internal sealed class SteamApiClient : ISteamApiClient, IDisposable
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<SteamApiClient>();

        private static readonly HttpClient SharedCatalogClient = new(SteamCatalog.CreateHandler());
        internal HttpClient CatalogClient { get; }

        /// <summary>
        /// Third-party helper class to make a calls to Steam API.
        /// </summary>
        private readonly SteamWebApiLib.SteamApiClient _steamApiClient;

        /// <inheritdoc />
        public string ApiKey { get; }


        public SteamApiClient(string apiKey, HttpClient? catalogClient = null)
            : this(
                new SteamApiConfig
                {
                    ApiKey = apiKey.ThrowIfNullOrWhiteSpace(nameof(apiKey)),
                    SteamStoreBaseUrl = "https://store.steampowered.com",
                },
                catalogClient
            )
        {
        }

        internal SteamApiClient(SteamApiConfig config, HttpClient? catalogClient = null)
        {
            ApiKey = config.ApiKey;
            CatalogClient = catalogClient ?? SharedCatalogClient;
            _steamApiClient = new SteamWebApiLib.SteamApiClient(config);
        }

        public Task<SteamBriefInfoContainer> GetAppListAsync(
            CancellationToken token = default)
        {
            return SteamCatalog.LoadAsync(CatalogClient, ApiKey, token);
        }

        public async Task<SteamGameInfo?> TryGetSteamAppAsync(int appId,
            SteamCountryCode countryCode, SteamResponseLanguage language,
            CancellationToken token = default)
        {
            _logger.Info($"Getting Steam game by app ID: \"{appId.ToString()}\" [countryCode: " +
                         $"{countryCode.ToString()}, language: {language.ToString()}].");

            try
            {
                var response = await GetAppDetailsAsync(appId, countryCode, language, token);
                var dateCulture = language switch
                {
                    SteamResponseLanguage.English => CultureInfo.InvariantCulture,
                    SteamResponseLanguage.German => CultureInfo.GetCultureInfo("de-DE"),
                    _ => CultureInfo.CurrentCulture,
                };
                return response is null ? null : DataMapperSteamGame.Transform(response, dateCulture);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Exception occurred during processing response for " +
                                 $"\"{appId.ToString()}\".");

                return null;
            }
        }

        private async Task<SteamApp?> GetAppDetailsAsync(
            int appId,
            SteamCountryCode countryCode,
            SteamResponseLanguage language,
            CancellationToken token
        )
        {
            // SteamWebApiLib 1.1.0 inserts a decimal point and parses prices in the current culture.
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                return await _steamApiClient.GetSteamAppAsync(
                    appId,
                    (CountryCode) countryCode,
                    (Language) language,
                    token
                );
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        #region IDisposable Implementation

        /// <summary>
        /// Boolean flag used to show that object has already been disposed.
        /// </summary>
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _steamApiClient.Dispose();

            _disposed = true;
        }

        #endregion
    }
}
