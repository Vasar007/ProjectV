using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Acolyte.Assertions;
using FileHelpers;
using ProjectV.Logging;

namespace ProjectV.IO.Input.File
{
    /// <summary>
    /// Provides simple and common methods to read data from files.
    /// </summary>
    public sealed class SimpleFileReader : IFileReader
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<SimpleFileReader>();

        /// <summary>
        /// Name of the column with Thing name.
        /// </summary>
        private readonly string _thingNameHeader;


        /// <summary>
        /// Creates instance with default values.
        /// </summary>
        /// <param name="thingNameHeader">Name of the header with Thing names.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="thingNameHeader" /> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="thingNameHeader" /> presents empty strings or contains only whitespaces.
        /// </exception>
        public SimpleFileReader(
            string thingNameHeader = "Thing Name")
        {
            _thingNameHeader = thingNameHeader.ThrowIfNullOrWhiteSpace(nameof(thingNameHeader));
        }

        #region IFileReader Implementation

        /// <inheritdoc />
        /// <remarks>
        /// File must contain specified column: <see cref="_thingNameHeader" />.
        /// </remarks>
        public IEnumerable<string> ReadFile(string filename)
        {
            _logger.Info($"Reading file \"{filename}\".");

            // Use HashSet to avoid duplicated data which can produce errors in further work.
            var result = new HashSet<string>();

            // With one column, a comma can only be a part of the title.
            IEnumerable<string> thingNames = HasOneColumn(filename)
                ? System.IO.File.ReadLines(filename).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line))
                : ReadRecords(filename);
            foreach (string thingName in thingNames)
            {
                if (result.Add(thingName))
                {
                    yield return thingName;
                }
            }
        }

        /// <inheritdoc />
        /// <remarks>
        /// File must contain specified column: <see cref="_thingNameHeader" />.
        /// </remarks>
        /// <exception cref="InvalidDataException">CSV file doesn't contain header.</exception>
        public IEnumerable<string> ReadCsvFile(string filename)
        {
            _logger.Info($"Reading CSV file \"{filename}\".");

            return CsvTitleReader.Read(filename, _thingNameHeader);
        }

        #endregion

        private static bool HasOneColumn(string filename)
        {
            string? header = System.IO.File.ReadLines(filename).FirstOrDefault();
            return header is null || !header.Contains(',');
        }

        private static IEnumerable<string> ReadRecords(string filename)
        {
            using var engine = new FileHelperAsyncEngine<InputFileData>();
            using (engine.BeginReadFile(filename))
            {
                foreach (InputFileData record in engine)
                {
                    yield return record.thingName;
                }
            }
        }
    }
}
