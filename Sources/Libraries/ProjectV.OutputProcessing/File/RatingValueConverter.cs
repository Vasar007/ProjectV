using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FileHelpers;

namespace ProjectV.IO.Output.File
{
    /// <summary>
    /// Class which is used to convert list to string for FileHelpers library.
    /// </summary>
    public sealed class RatingValueConverter : ConverterBase
    {
        private static readonly char _separator = '|';


        /// <summary>
        /// Creates instance with default values.
        /// </summary>
        public RatingValueConverter()
        {
        }

        #region ConverterBase Overridden Methods

        /// <inheritdoc />
        public override object StringToField(string from)
        {
            var values = from.Split(_separator);
            return values.Select(value => double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture)).ToList();
        }

        /// <inheritdoc />
        public override string FieldToString(object fieldValue)
        {
            if (fieldValue is IList<double> value)
            {
                var scores = value.Select(score => score.ToString(CultureInfo.InvariantCulture));
                return string.Join(_separator + " ", scores);
            }

            throw new ArgumentException($"Object value is not a {nameof(IList<double>)}",
                                        nameof(fieldValue));
        }

        #endregion
    }
}
