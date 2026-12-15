using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProjectV.Models.Data;
using SteamWebApiLib.Models.AppDetails;

namespace ProjectV.SteamService.Mappers
{
    public sealed class DataMapperSteamGame : IDataMapper<SteamApp, SteamGameInfo?>
    {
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
                dataObject.Genres is null ||
                !DateTime.TryParse(dataObject.ReleaseDate?.Date, dateCulture, DateTimeStyles.None, out var releaseDate))
            {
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
