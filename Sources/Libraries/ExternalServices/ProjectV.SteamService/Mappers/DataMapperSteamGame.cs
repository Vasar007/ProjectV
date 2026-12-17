using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProjectV.Logging;
using ProjectV.Models.Data;
using SteamWebApiLib.Models.AppDetails;

namespace ProjectV.SteamService.Mappers
{
    public sealed class DataMapperSteamGame : IDataMapper<SteamApp, SteamGameInfo?>
    {
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<DataMapperSteamGame>();

        public DataMapperSteamGame()
        {
        }

        #region IDataMapper<SteamApp, SteamGameInfo?> Implementation

        public SteamGameInfo? Transform(SteamApp dataObject)
        {
            return Transform(dataObject, CultureInfo.CurrentCulture);
        }

        internal static SteamGameInfo? Transform(SteamApp dataObject, CultureInfo dateCulture)
        {
            var prices = dataObject.PriceOverview;
            if (prices is null && !dataObject.IsFree)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(dataObject.Name) ||
                dataObject.ShortDescription is null ||
                dataObject.HeaderImage is null ||
                dataObject.Genres is null)
            {
                _logger.Warn($"Steam app {dataObject.SteamAppId} is missing required store details.");
                return null;
            }

            if (!DateTime.TryParse(dataObject.ReleaseDate?.Date, dateCulture, DateTimeStyles.None, out var releaseDate))
            {
                _logger.Warn($"Steam app {dataObject.SteamAppId} has no valid release date.");
                return null;
            }

            decimal price = Convert.ToDecimal(prices?.Final ?? 0);
            IReadOnlyList<int> genreIds = dataObject.Genres.Select(genre => genre.Id).ToList();

            return new SteamGameInfo(
                thingId: dataObject.SteamAppId,
                title: dataObject.Name,
                voteCount: prices?.DiscountPercent ?? 0,
                voteAverage: prices?.Initial ?? 0,
                overview: dataObject.ShortDescription,
                releaseDate: releaseDate,
                price: price,
                requiredAge: dataObject.RequiredAge,
                genreIds: genreIds,
                posterPath: dataObject.HeaderImage
            );
        }

        #endregion
    }
}
