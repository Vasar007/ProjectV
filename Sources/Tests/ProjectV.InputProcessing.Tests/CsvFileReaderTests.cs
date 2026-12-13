using System;
using System.Globalization;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using ProjectV.IO.Input.File;
using Xunit;

namespace ProjectV.InputProcessing.Tests
{
    [Trait("Category", "Integration")]
    public sealed class CsvFileReaderTests
    {
        private const string RepeatedTitle = "Dune";
        private const string QuotedTitle = "Arrival, Part 1";
        private const string WatchedTitle = "Moon";

        public CsvFileReaderTests()
        {
        }

        #region ReadThingNames Tests

        [Theory]
        [InlineData(false, new[] { RepeatedTitle, QuotedTitle, WatchedTitle })]
        [InlineData(true, new[] { RepeatedTitle, QuotedTitle })]
        public void ReadThingNames_UsesNamedColumnsAndSkipsEmptyOrRepeatedTitles(
            bool filterByStatus,
            string[] expectedTitles
        )
        {
            // Arrange.
            var reader = CreateReader(filterByStatus);
            string path = CreateCsvFile();
            var previousCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

                // Act.
                string[] titles = reader.ReadThingNames(path).ToArray();

                // Assert.
                titles.Should().Equal(expectedTitles);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        #endregion

        #region Helper Methods

        private static LocalFileReader CreateReader(bool filterByStatus)
        {
            IFileReader reader = filterByStatus ? new FilterFileReader() : new SimpleFileReader();
            return new LocalFileReader(reader);
        }

        private static string CreateCsvFile()
        {
            string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.CSV");
            File.WriteAllLines(
                path,
                new[]
                {
                    "Status,Thing Name",
                    $",{RepeatedTitle}",
                    ",",
                    $",\"{QuotedTitle}\"",
                    $"Watched,{WatchedTitle}",
                    $",{RepeatedTitle}",
                }
            );
            return path;
        }

        #endregion
    }
}
