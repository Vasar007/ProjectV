using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.Logging;
using ProjectV.Models.Data;
using ProjectV.SteamService.Mappers;
using ProjectV.SteamService.Models;
using SteamWebApiLib;

namespace ProjectV.SteamService
{
    internal sealed class SteamApiClient : ISteamApiClient, IDisposable
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<SteamApiClient>();

        private readonly SteamWebApiLib.SteamApiClient _steamApiClient;

        /// <inheritdoc />
        public string ApiKey { get; }


        public SteamApiClient(string apiKey)
            : this(new SteamApiConfig { ApiKey = apiKey.ThrowIfNullOrWhiteSpace(nameof(apiKey)) })
        {
        }

        internal SteamApiClient(SteamApiConfig config, HttpMessageHandler? catalogHandler = null)
        {
            ApiKey = config.ApiKey ?? throw new ArgumentException("A Steam API key is required.", nameof(config));
            config.CatalogGamesOnly = true;
            if (catalogHandler is null)
            {
                _steamApiClient = new SteamWebApiLib.SteamApiClient(config);
                return;
            }

            var storeHandler = new HttpClientHandler();
            try
            {
                _steamApiClient = SteamWebApiLib.SteamApiClient.CreateWithHandlers(config, storeHandler, catalogHandler);
            }
            catch
            {
                // The caller still owns the catalog handler if construction fails.
                storeHandler.Dispose();
                throw;
            }
        }

        public async Task<SteamBriefInfoContainer> GetAppListAsync(
            CancellationToken token = default)
        {
            var catalog = await _steamApiClient.GetAppListAsync(token);
            var apps = catalog.Apps ?? throw new InvalidDataException("Steam returned no catalog.");
            var results = new SteamBriefInfo[apps.Length];
            for (int i = 0; i < apps.Length; ++i)
            {
                token.ThrowIfCancellationRequested();
                var app = apps[i];
                if (app?.Name is null)
                {
                    throw new InvalidDataException("Steam returned an incomplete catalog entry.");
                }

                results[i] = new SteamBriefInfo(app.AppId, app.Name);
            }
            return new SteamBriefInfoContainer(results);
        }

        public async Task<SteamGameInfo?> TryGetSteamAppAsync(int appId,
            SteamCountryCode countryCode, SteamResponseLanguage language,
            CancellationToken token = default)
        {
            _logger.Info($"Getting Steam game by app ID: \"{appId.ToString()}\" [countryCode: " +
                         $"{countryCode.ToString()}, language: {language.ToString()}].");

            try
            {
                var response = await _steamApiClient.GetSteamAppAsync(
                    appId, (CountryCode) countryCode, (Language) language, token
                );
                var dateCulture = language switch
                {
                    SteamResponseLanguage.English => CultureInfo.InvariantCulture,
                    SteamResponseLanguage.German => CultureInfo.GetCultureInfo("de-DE"),
                    _ => CultureInfo.CurrentCulture,
                };
                return DataMapperSteamGame.Transform(response, dateCulture);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Exception occurred during processing response for " +
                                 $"\"{appId.ToString()}\".");

                return null;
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
