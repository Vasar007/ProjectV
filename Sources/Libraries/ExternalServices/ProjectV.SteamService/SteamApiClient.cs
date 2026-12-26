using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Newtonsoft.Json;
using ProjectV.Logging;
using ProjectV.Models.Data;
using ProjectV.SteamService.Mappers;
using ProjectV.SteamService.Models;
using SteamWebApiLib;
using SteamWebApiLib.Exceptions;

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
            : this(apiKey, static _ => (
                new HttpClientHandler(),
                new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }
            ))
        {
        }

        internal SteamApiClient(
            string apiKey,
            Func<SteamApiConfig, (HttpMessageHandler Store, HttpMessageHandler Catalog)> createHandlers
        )
        {
            ApiKey = apiKey.ThrowIfNullOrWhiteSpace(nameof(apiKey));
            var config = new SteamApiConfig
            {
                ApiKey = ApiKey,
                CatalogGamesOnly = true,
            };
            var (store, catalog) = createHandlers(config);
            var checkedStore = new SteamStoreReplyHandler(store);
            try
            {
                _steamApiClient = SteamWebApiLib.SteamApiClient.CreateWithHandlers(config, checkedStore, catalog);
            }
            catch
            {
                checkedStore.Dispose();
                catalog.Dispose();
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
            catch (Exception ex) when (IsUnavailableGame(ex, appId))
            {
                _logger.Warn(ex, "Exception occurred during processing response for " +
                                 $"\"{appId.ToString()}\".");

                return null;
            }
        }

        private static bool IsUnavailableGame(Exception error, int appId)
        {
            // The SDK expects an integer age and a complete price. Other errors can mean a broken reply.
            string data = appId.ToString(CultureInfo.InvariantCulture) + ".data.";
            return error switch
            {
                SteamApiBadRequestException => true,
                JsonReaderException reader => reader.Path == data + "required_age",
                // A reply cut after the age has the same path but no conversion error.
                JsonSerializationException json => json.Path == data + "price_overview" ||
                    (json.Path == data + "required_age" && json.InnerException is InvalidCastException),
                _ => false,
            };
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
