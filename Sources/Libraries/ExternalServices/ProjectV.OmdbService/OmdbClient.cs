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
            Error = static (_, args) => args.ErrorContext.Handled =
                args.ErrorContext.Member is not null && args.ErrorContext.Error is not JsonReaderException,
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

            using var reply = await _httpClient.GetAsync(CreateQuery(title, fullPlot));
            if (!reply.IsSuccessStatusCode)
            {
                string message = $"OMDb answered the request for \"{title}\" with HTTP status " +
                                 $"{((int) reply.StatusCode).ToString()} ({reply.StatusCode.ToString()}).";
                _logger.Warn(message);
                throw new HttpRequestException(message, null, reply.StatusCode);
            }

            string json = await reply.Content.ReadAsStringAsync();
            Item? response;
            try
            {
                response = JsonConvert.DeserializeObject<Item>(json, _serializerSettings);
            }
            catch (JsonException)
            {
                throw new HttpRequestException("OMDb returned an unreadable response.");
            }

            if (string.Equals(response?.Response, "False", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(response?.Error, "Movie not found!", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (response is null || !string.Equals(response.Response, "True", StringComparison.OrdinalIgnoreCase))
            {
                throw new HttpRequestException("OMDb did not answer the movie search.");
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
