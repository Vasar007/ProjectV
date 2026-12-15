using System;
using System.Threading.Tasks;
using Acolyte.Assertions;
using OMDbApiNet;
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

        /// <summary>
        /// Third-party helper class to make a calls to OMDb API.
        /// </summary>
        private readonly AsyncOmdbClient _omdbClient;

        /// <inheritdoc />
        public string ApiKey { get; }

        public bool UseRottenTomatoesRatings { get; }


        public OmdbClient(string apikey, bool rottenTomatoesRatings = false)
        {
            ApiKey = apikey.ThrowIfNullOrWhiteSpace(nameof(apikey));
            UseRottenTomatoesRatings = rottenTomatoesRatings;

            _omdbClient = new AsyncOmdbClient(apikey, rottenTomatoesRatings);
        }

        public async Task<OmdbMovieInfo?> TryGetItemByTitleAsync(string title,
            bool fullPlot = false)
        {
            title.ThrowIfNullOrWhiteSpace(nameof(title));

            _logger.Info($"Getting OMDb item by title \"{title}\" " +
                         $"[fullPlot: {fullPlot.ToString()}].");

            Item response;
            try
            {
                response = await _omdbClient.GetItemByTitleAsync(title, fullPlot);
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

        public void Dispose()
        {
            // Nothing to dispose.
        }

        #endregion
    }
}
