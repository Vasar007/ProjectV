using System;
using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using ProjectV.InputProcessing.Tests.Helpers;
using ProjectV.InputProcessing.Tests.TestCases;
using ProjectV.Tests.Cases;
using ProjectV.Tests.Files;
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
            var reader = CsvInput.CreateReader(selection.FilterByStatus);
            using var csv = new CsvTestScope(CultureInfo.InvariantCulture);
            csv.Write(CsvInput.TitleSelection);

            // Act.
            string[] titles = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            titles.Should().Equal(selection.ExpectedTitles);
        }

        [Theory]
        [ClassData(typeof(CsvTitleSelectionCases))]
        public void ReadThingNames_PreservesTheRegionalSeparatorInsideAQuotedTitle(
            TestCase<CsvTitleSelection> testCase
        )
        {
            // Arrange.
            var reader = CsvInput.CreateReader(testCase.Value.FilterByStatus);
            using var csv = CsvTestScope.WithSeparator("؛");
            csv.Write("Status؛Thing Name\n؛\"Moon؛ Part 1\"\n؛\n؛\"Moon؛ Part 1\"\nWatched؛Dune\n");

            // Act.
            var titles = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            var expected = testCase.Value.FilterByStatus
                ? new[] { "Moon؛ Part 1" }
                : new[] { "Moon؛ Part 1", "Dune" };
            titles.Should().Equal(expected);
        }

        [Fact]
        public void ReadThingNames_PreservesBlankLinesAndRejectsStrayQuotesWithARegionalSeparator()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: true);
            using var csv = CsvTestScope.WithSeparator("؛");
            csv.Write("Status؛Thing Name\n؛\"A\n\nB\"\n؛\"A\nB\"\n");

            // Act.
            var titles = reader.ReadThingNames(csv.FilePath).ToArray();
            csv.Write("Status؛Thing Name\n؛Moon\"foo\n");
            Action malformed = () => reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            titles.Should().Equal("A\n\nB", "A\nB");
            malformed.Should().ThrowExactly<CsvHelper.CsvFormatException>();
        }

        [Fact]
        public void ReadThingNames_PreservesAQuotedSemicolonInARegionalFile()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: true);
            using var csv = new CsvTestScope(CultureInfo.GetCultureInfo("de-DE"));
            csv.Write("Status;Thing Name\n;\"Moon; Part 1\"\nWatched;Dune\n");

            // Act.
            var titles = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            titles.Should().Equal("Moon; Part 1");
        }

        [Theory]
        [ClassData(typeof(CsvTitleSelectionCases))]
        public void ReadThingNames_AcceptsCommaAndRegionalHeaders(TestCase<CsvTitleSelection> testCase)
        {
            // Arrange.
            var selection = testCase.Value;
            var reader = CsvInput.CreateReader(selection.FilterByStatus);
            using var csv = new CsvTestScope(CultureInfo.GetCultureInfo("de-DE"));
            csv.Write(CsvInput.TitleSelection);

            // Act.
            var comma = reader.ReadThingNames(csv.FilePath).ToArray();
            csv.Write("\"Notes;\noptional\",Status,Thing Name\nOK,,Arrival\n");
            var quotedHeader = reader.ReadThingNames(csv.FilePath).ToArray();
            csv.Write("Status;Thing Name\n;\"Moon, Part 1\"\n;Dune\n");
            var regional = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            comma.Should().Equal(selection.ExpectedTitles);
            quotedHeader.Should().Equal("Arrival");
            regional.Should().Equal("Moon, Part 1", "Dune");
        }

        [Fact]
        public void ReadThingNames_PreservesCommasInSingleColumnRegionalTitles()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: false);
            using var csv = new CsvTestScope(CultureInfo.GetCultureInfo("de-DE"));
            csv.Write("Thing Name\nMoon, Part 1\nMoon, Part 2\n");

            // Act.
            var titles = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            titles.Should().Equal("Moon, Part 1", "Moon, Part 2");
        }

        [Fact]
        public void ReadThingNames_PreservesUnquotedCommasInASingleCommaSeparatedColumn()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: false);
            using var csv = new CsvTestScope(CultureInfo.InvariantCulture);
            csv.Write("Thing Name\nMoon, Part 1\nDune,\n,\n\"Moon, Part 2\"\n");

            // Act.
            var titles = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            titles.Should().Equal("Moon, Part 1", "Dune", "Moon, Part 2");
        }

        [Fact]
        public void ReadThingNames_KeepsAQuotedTrailingCommaBeforeEmptyFields()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: false);
            using var csv = new CsvTestScope(CultureInfo.InvariantCulture);
            csv.Write("Thing Name\n\"Moon,\",\nDune,,\n");

            // Act.
            var titles = reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            titles.Should().Equal("Moon,", "Dune");
        }

        [Fact]
        public void ReadThingNames_PreservesCommasInAOneColumnTextFile()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: false);
            using var text = new CsvTestScope(CultureInfo.InvariantCulture, ".txt");
            text.Write("Thing Name\nMoon, Part 1\n\nDune\nMoon, Part 1\n");

            // Act.
            var titles = reader.ReadThingNames(text.FilePath).ToArray();

            // Assert.
            titles.Should().Equal("Moon, Part 1", "Dune");
        }

        [Fact]
        public void ReadThingNames_RejectsAnExtraFieldInATextFileWithSeveralColumns()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: false);
            using var text = new CsvTestScope(CultureInfo.InvariantCulture, ".txt");
            text.Write("Thing Name,Status\nMoon,Watched\n");

            // Act.
            Action read = () => reader.ReadThingNames(text.FilePath).ToArray();

            // Assert.
            read.Should().Throw<FileHelpers.FileHelpersException>();
        }

        [Fact]
        public void ReadThingNames_RejectsAnUnclosedQuotedTitle()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: false);
            using var csv = new CsvTestScope(CultureInfo.InvariantCulture);
            csv.Write("Status,Thing Name\n,Moon\n,\"Dune\n,Arrival\n");

            // Act.
            Action read = () => reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            read.Should().ThrowExactly<CsvHelper.CsvFormatException>();
        }

        [Fact]
        public void ReadThingNames_RejectsAMissingStatusField()
        {
            // Arrange.
            var reader = CsvInput.CreateReader(filterByStatus: true);
            using var csv = new CsvTestScope(CultureInfo.InvariantCulture);
            csv.Write("Thing Name,Status\nDune\n");

            // Act.
            Action read = () => reader.ReadThingNames(csv.FilePath).ToArray();

            // Assert.
            read.Should().ThrowExactly<IndexOutOfRangeException>();
        }

        #endregion
    }
}
