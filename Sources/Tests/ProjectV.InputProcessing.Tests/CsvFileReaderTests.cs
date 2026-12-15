using System;
using System.Globalization;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using ProjectV.InputProcessing.Tests.TestCases;
using ProjectV.IO.Input.File;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.InputProcessing.Tests
{
    [Trait("Category", "Integration")]
    public sealed class CsvFileReaderTests
    {
        public CsvFileReaderTests()
        {
        }

        #region ReadThingNames Tests

        [Theory]
        [ClassData(typeof(CsvTitleSelectionCases))]
        public void ReadThingNames_UsesNamedColumnsAndSkipsEmptyOrRepeatedTitles(
            TestCase<CsvTitleSelection> testCase
        )
        {
            // Arrange.
            var selection = testCase.Value;
            var reader = CreateReader(selection.FilterByStatus);
            string path = CreateCsvFile();
            var previousCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

                // Act.
                string[] titles = reader.ReadThingNames(path).ToArray();

                // Assert.
                titles.Should().Equal(selection.ExpectedTitles);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Theory]
        [ClassData(typeof(CsvTitleSelectionCases))]
        public void ReadThingNames_PreservesTheRegionalSeparatorInsideAQuotedTitle(
            TestCase<CsvTitleSelection> testCase
        )
        {
            // Arrange.
            var reader = CreateReader(testCase.Value.FilterByStatus);
            var previousCulture = CultureInfo.CurrentCulture;
            var culture = (CultureInfo) CultureInfo.InvariantCulture.Clone();
            culture.TextInfo.ListSeparator = "؛";
            string path = CreateCsvFile();
            try
            {
                CultureInfo.CurrentCulture = culture;
                File.WriteAllText(path, "Status؛Thing Name\n؛\"Moon؛ Part 1\"\n؛\n؛\"Moon؛ Part 1\"\nWatched؛Dune\n");

                // Act.
                var titles = reader.ReadThingNames(path).ToArray();

                // Assert.
                var expected = testCase.Value.FilterByStatus
                    ? new[] { "Moon؛ Part 1" }
                    : new[] { "Moon؛ Part 1", "Dune" };
                titles.Should().Equal(expected);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadThingNames_PreservesBlankLinesAndRejectsStrayQuotesWithARegionalSeparator()
        {
            // Arrange.
            var reader = CreateReader(filterByStatus: true);
            var previousCulture = CultureInfo.CurrentCulture;
            var culture = (CultureInfo) CultureInfo.InvariantCulture.Clone();
            culture.TextInfo.ListSeparator = "؛";
            string path = CreateCsvFile();
            try
            {
                CultureInfo.CurrentCulture = culture;
                File.WriteAllText(path, "Status؛Thing Name\n؛\"A\n\nB\"\n؛\"A\nB\"\n");

                // Act.
                var titles = reader.ReadThingNames(path).ToArray();
                File.WriteAllText(path, "Status؛Thing Name\n؛Moon\"foo\n");
                Action malformed = () => reader.ReadThingNames(path).ToArray();

                // Assert.
                titles.Should().Equal("A\n\nB", "A\nB");
                malformed.Should().ThrowExactly<CsvHelper.CsvFormatException>();
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadThingNames_PreservesAQuotedSemicolonInARegionalFile()
        {
            // Arrange.
            var reader = CreateReader(filterByStatus: true);
            var previousCulture = CultureInfo.CurrentCulture;
            string path = CreateCsvFile();
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                File.WriteAllText(path, "Status;Thing Name\n;\"Moon; Part 1\"\nWatched;Dune\n");

                // Act.
                var titles = reader.ReadThingNames(path).ToArray();

                // Assert.
                titles.Should().Equal("Moon; Part 1");
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Theory]
        [ClassData(typeof(CsvTitleSelectionCases))]
        public void ReadThingNames_AcceptsCommaAndRegionalHeaders(TestCase<CsvTitleSelection> testCase)
        {
            // Arrange.
            var selection = testCase.Value;
            var reader = CreateReader(selection.FilterByStatus);
            var previousCulture = CultureInfo.CurrentCulture;
            string path = CreateCsvFile();
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

                // Act.
                var comma = reader.ReadThingNames(path).ToArray();
                File.WriteAllText(path, "\"Notes;\noptional\",Status,Thing Name\nOK,,Arrival\n");
                var quotedHeader = reader.ReadThingNames(path).ToArray();
                File.WriteAllText(path, "Status;Thing Name\n;\"Moon, Part 1\"\n;Dune\n");
                var regional = reader.ReadThingNames(path).ToArray();

                // Assert.
                comma.Should().Equal(selection.ExpectedTitles);
                quotedHeader.Should().Equal("Arrival");
                regional.Should().Equal("Moon, Part 1", "Dune");
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadThingNames_PreservesCommasInSingleColumnRegionalTitles()
        {
            // Arrange.
            var reader = CreateReader(filterByStatus: false);
            var previousCulture = CultureInfo.CurrentCulture;
            string path = CreateCsvFile();
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                File.WriteAllText(path, "Thing Name\nMoon, Part 1\nMoon, Part 2\n");

                // Act.
                var titles = reader.ReadThingNames(path).ToArray();

                // Assert.
                titles.Should().Equal("Moon, Part 1", "Moon, Part 2");
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadThingNames_RejectsAnUnclosedQuotedTitle()
        {
            // Arrange.
            var reader = CreateReader(filterByStatus: false);
            string path = CreateCsvFile();
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                File.WriteAllText(path, "Status,Thing Name\n,Moon\n,\"Dune\n,Arrival\n");

                // Act.
                Action read = () => reader.ReadThingNames(path).ToArray();

                // Assert.
                read.Should().ThrowExactly<CsvHelper.CsvFormatException>();
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
                File.Delete(path);
            }
        }

        [Fact]
        public void ReadThingNames_RejectsAMissingStatusField()
        {
            // Arrange.
            var reader = CreateReader(filterByStatus: true);
            string path = CreateCsvFile();
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                File.WriteAllText(path, "Thing Name,Status\nDune\n");

                // Act.
                Action read = () => reader.ReadThingNames(path).ToArray();

                // Assert.
                read.Should().ThrowExactly<IndexOutOfRangeException>();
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
                    $",{CsvTitleSelectionCases.RepeatedTitle}",
                    ",",
                    $",\"{CsvTitleSelectionCases.QuotedTitle}\"",
                    $"Watched,{CsvTitleSelectionCases.WatchedTitle}",
                    $",{CsvTitleSelectionCases.RepeatedTitle}",
                }
            );
            return path;
        }

        #endregion
    }
}
