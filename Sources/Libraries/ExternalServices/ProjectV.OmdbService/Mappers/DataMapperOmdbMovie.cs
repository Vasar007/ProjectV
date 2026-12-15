using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OMDbApiNet.Model;
using ProjectV.Models.Data;

namespace ProjectV.OmdbService.Mappers
{
    public sealed class DataMapperOmdbMovie : IDataMapper<Item, OmdbMovieInfo>
    {
        public DataMapperOmdbMovie()
        {
        }

        #region IDataMapper<Item, OmdbMovieInfo> Implementation

        public OmdbMovieInfo Transform(Item dataObject)
        {
            return TryTransform(dataObject) ?? throw new FormatException("Invalid OMDb movie data.");
        }

        #endregion

        internal static OmdbMovieInfo? TryTransform(Item dataObject)
        {
            var culture = CultureInfo.InvariantCulture;
            if (string.IsNullOrWhiteSpace(dataObject.Title) || dataObject.Genre is null ||
                dataObject.ImdbId is not { Length: > 2 } ||
                !int.TryParse(dataObject.ImdbId.AsSpan(2), NumberStyles.None, culture, out int thingId))
            {
                return null;
            }

            if (!int.TryParse(dataObject.ImdbVotes, NumberStyles.AllowThousands, culture, out int voteCount) ||
                !double.TryParse(dataObject.ImdbRating, NumberStyles.AllowDecimalPoint, culture, out double voteAverage) ||
                !double.IsFinite(voteAverage) ||
                !DateTime.TryParseExact(dataObject.Released, "d MMM yyyy", culture, DateTimeStyles.None, out var releaseDate))
            {
                return null;
            }

            int metascore = 0;
            if (!string.Equals(dataObject.Metascore, "N/A", StringComparison.OrdinalIgnoreCase) &&
                !int.TryParse(dataObject.Metascore, NumberStyles.None, culture, out metascore))
            {
                return null;
            }

            IReadOnlyList<string> genreIds = dataObject.Genre
                .Split(',')
                .Select(genre => genre.Trim())
                .ToList();

            return new OmdbMovieInfo(
                thingId: thingId,
                title: dataObject.Title,
                voteCount: voteCount,
                voteAverage: voteAverage,
                overview: dataObject.Plot,
                releaseDate: releaseDate,
                metascore: metascore,
                rated: dataObject.Rated,
                genreIds: genreIds,
                posterPath: dataObject.Poster
            );
        }
    }
}
