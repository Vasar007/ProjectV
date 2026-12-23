using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Newtonsoft.Json;
using OMDbApiNet.Model;
using ProjectV.Logging;
using ProjectV.Models.Data;
using ProjectV.OmdbService.Mappers;

namespace ProjectV.OmdbService
{
    internal sealed class OmdbClient : IOmdbClient, IDisposable
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<OmdbClient>();

        private static readonly Uri _serviceAddress = new("https://www.omdbapi.com/");

        private static readonly JsonSerializerSettings _serializerSettings = new()
        {
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            DateParseHandling = DateParseHandling.None,
            // A malformed optional field must not lose the movie. The mapper checks the required fields.
            Error = static (_, args) => args.ErrorContext.Handled = true,
        };

        private readonly HttpClient _httpClient;

        /// <inheritdoc />
        public string ApiKey { get; }

        public bool UseRottenTomatoesRatings { get; }


        public OmdbClient(string apikey, bool rottenTomatoesRatings = false)
            : this(apikey, _serviceAddress, rottenTomatoesRatings)
        {
        }

        internal OmdbClient(string apikey, Uri serviceAddress, bool rottenTomatoesRatings = false)
        {
            ApiKey = apikey.ThrowIfNullOrWhiteSpace(nameof(apikey));
            UseRottenTomatoesRatings = rottenTomatoesRatings;

            _httpClient = new HttpClient { BaseAddress = serviceAddress };
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<OmdbMovieInfo?> TryGetItemByTitleAsync(string title,
            bool fullPlot = false)
        {
            title.ThrowIfNullOrWhiteSpace(nameof(title));

            _logger.Info($"Getting OMDb item by title \"{title}\" " +
                         $"[fullPlot: {fullPlot.ToString()}].");

            Item? response;
            try
            {
                using var reply = await _httpClient.GetAsync(CreateQuery(title, fullPlot));
                if (!reply.IsSuccessStatusCode)
                {
                    _logger.Warn($"OMDb answered the request for \"{title}\" with HTTP status " +
                                 $"{((int) reply.StatusCode).ToString()} ({reply.StatusCode.ToString()}).");

                    return null;
                }

                string json = await reply.Content.ReadAsStringAsync();
                response = JsonConvert.DeserializeObject<Item>(json, _serializerSettings);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, $"Exception occurred during processing response for \"{title}\".");

                return null;
            }

            if (response is null || !string.Equals(response.Response, "True", StringComparison.OrdinalIgnoreCase))
            {
                _logger.Warn($"Got response for \"{title}\" with negative result.");

                return null;
            }

            var movie = DataMapperOmdbMovie.TryTransform(response);
            if (movie is null)
            {
                _logger.Warn($"OMDb returned incomplete or invalid data for \"{title}\".");
            }

            return movie;
        }

        #region IDisposable Implementation

        /// <summary>
        /// Boolean flag used to show that object has already been disposed.
        /// </summary>
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _httpClient.Dispose();

            _disposed = true;
        }

        #endregion

        private string CreateQuery(string title, bool fullPlot)
        {
            string searchTitle = string.Join(' ', title.Split((char[]?) null, StringSplitOptions.RemoveEmptyEntries));

            return $"?apikey={Uri.EscapeDataString(ApiKey)}" +
                   $"&t={Uri.EscapeDataString(searchTitle)}" +
                   $"&plot={(fullPlot ? "full" : "short")}" +
                   $"&tomatoes={UseRottenTomatoesRatings.ToString()}";
        }
    }
}
