using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.Core.Tests.Helpers.GoogleDrive;
using ProjectV.Core.Tests.TestCases;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.Core.Tests.Scenarios
{
    [CollectionDefinition(nameof(GoogleDriveTransferTests), DisableParallelization = true)]
    public sealed class DriveTempCollection
    {
    }

    [Collection(nameof(GoogleDriveTransferTests))]
    [Trait("Category", "Integration")]
    public sealed class GoogleDriveTransferTests : GoogleDriveTransferTestBase
    {
        private const string Name = "Film.ratings.csv";
        private const string Title = "Solaris";
        private const int Rating = 8;
        private const string SheetType = "application/vnd.google-apps.spreadsheet";
        private const string CsvType = "text/csv";
        private const string NextPage = "more";

        public GoogleDriveTransferTests()
        {
        }

        #region SaveResults Tests

        [Fact]
        public async Task SaveResults_OnlySimilarNames_CreatesCsvWithFullName()
        {
            // Arrange.
            const string name = @"../O'Brien\Film.ratings.csv";
            Drive.ListFiles(name + ".bak", CsvType);

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), name);

            // Assert.
            saved.Should().BeTrue();
            Drive.Query.Should().Contain(@"'../O\'Brien\\Film.ratings.csv'");
            Drive.UploadMethod.Should().Be(HttpMethod.Post);
            Drive.UploadPath.Should().Be("/upload/drive/v3/files");
            var staged = StagedFiles.Should().ContainSingle().Which;
            staged.Directory!.Parent!.FullName.Should().Be(TempPath);
            AssertUploadMetadata(name, CsvType);
            Drive.ContentType.Should().Be(CsvType);
            Drive.UploadedCsv.Should().Contain($"\"{Title}\",{Rating}");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_FullNameMatchesIgnoringCase_UpdatesOnlyThatFileWithCsvContent()
        {
            // Arrange.
            string existing = Name.ToUpperInvariant();
            Drive.ListFirstPage(NextPage);
            Drive.ListFiles(existing, SheetType);

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            saved.Should().BeTrue();
            Drive.UploadMethod.Should().Be(HttpMethod.Patch);
            Drive.PageToken.Should().Be(NextPage);
            Drive.UploadPath.Should().Be("/upload/drive/v3/files/target");
            AssertUploadMetadata(existing, SheetType);
            Drive.ContentType.Should().Be(CsvType);
            Drive.UploadedCsv.Should().Contain($"\"{Title}\",{Rating}");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_ExistingCsvWithoutExtension_UpdatesAsCsv()
        {
            // Arrange.
            const string name = "Ratings";
            Drive.ListFiles(name, CsvType);

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), name);

            // Assert.
            saved.Should().BeTrue();
            Drive.UploadMethod.Should().Be(HttpMethod.Patch);
            Drive.UploadPath.Should().Be("/upload/drive/v3/files/target");
            AssertUploadMetadata(name, CsvType);
            Drive.ContentType.Should().Be(CsvType);
            Drive.UploadedCsv.Should().Contain($"\"{Title}\",{Rating}");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_DuplicateNamesOnSamePage_RejectsBothFiles()
        {
            // Arrange.
            Drive.ListFiles(Name, CsvType, otherName: Name);

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(1);
            AssertNoUpload(Name);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_DuplicateNameOnNextPage_RejectsBothFiles()
        {
            // Arrange.
            Drive.ListFirstPage(NextPage, Name, CsvType);
            Drive.ListFiles(Name.ToUpperInvariant(), CsvType);

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            Drive.PageToken.Should().Be(NextPage);
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(2);
            AssertNoUpload(Name);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_ListFailsAfterMatch_DoesNotUpload()
        {
            // Arrange.
            Drive.ListFirstPage(NextPage, Name, CsvType);
            Drive.FailListing(HttpStatusCode.BadRequest, "Invalid page");

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            Drive.PageToken.Should().Be(NextPage);
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(2);
            AssertNoUpload(Name);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_IncompleteSearch_DoesNotCreateFile()
        {
            // Arrange.
            Drive.ReportIncompleteSearch();

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(1);
            AssertNoUpload(Name);
            TempEntries.Should().BeEmpty();
            Drive.Fields.Should().Contain("incompleteSearch");
        }

        [Fact]
        public async Task SaveResults_UnknownTargetType_DoesNotReplaceContent()
        {
            // Arrange.
            Drive.ListFiles(Name, mimeType: null);

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(1);
            AssertNoUpload(Name);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_PdfWithCsvName_DoesNotReplaceContent()
        {
            // Arrange.
            Drive.ListFiles(Name, "application/pdf");

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(1);
            AssertNoUpload(Name);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_UploadRejected_ReturnsFalseAndRemovesCsv()
        {
            // Arrange.
            Drive.TransferStatus = HttpStatusCode.BadRequest;

            // Act.
            bool saved = await Writer.SaveResults(CreateResults(Title, Rating), Name);

            // Assert.
            saved.Should().BeFalse();
            Drive.UploadMethod.Should().Be(HttpMethod.Post);
            AssertUploadMetadata(Name, CsvType);
            Drive.ContentType.Should().Be(CsvType);
            Drive.UploadedCsv.Should().Contain($"\"{Title}\",{Rating}");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveResults_InvalidRow_RemovesPartialFileBeforeAnyRequest()
        {
            // Arrange.
            var results = CreateResults(Title, Rating);
            results[0][0] = null!;

            // Act.
            bool saved = await Writer.SaveResults(results, Name);

            // Assert.
            saved.Should().BeFalse();
            Drive.Requests.Should().Be(0);
            TempEntries.Should().BeEmpty();
        }

        #endregion

        #region ReadThingNames Tests

        [Theory]
        [ClassData(typeof(DriveCsvNameCases))]
        public void ReadThingNames_CsvWithoutCsvExtension_DownloadsAndParsesCsv(TestCase<string> name)
        {
            // Arrange.
            Drive.ListFiles(name.Value, CsvType);
            Drive.Download = $"Thing Name\n\"{Title}\"\n";

            // Act.
            string[] titles = Reader.ReadThingNames(name.Value).ToArray();

            // Assert.
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target?").And.Contain("alt=media");
            titles.Should().Equal(Title);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public void ReadThingNames_PdfWithCsvName_SkipsTheDownload()
        {
            // Arrange.
            Drive.ListFiles(Name, "application/pdf");

            // Act.
            var titles = Reader.ReadThingNames(Name).ToArray();

            // Assert.
            titles.Should().BeEmpty();
            Drive.Requests.Should().Be(1);
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public void ReadThingNames_PlainTextWithCsvName_UsesTextReader()
        {
            // Arrange.
            Drive.ListFiles(Name, "text/plain");
            Drive.Download = $"Title\n{Title}\n";

            // Act.
            string[] titles = Reader.ReadThingNames(Name).ToArray();

            // Assert.
            titles.Should().Equal(Title);
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target?").And.Contain("alt=media");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public void ReadThingNames_MissingType_UsesCsvExtension()
        {
            // Arrange.
            Drive.ListFiles(Name, mimeType: null);
            Drive.Download = $"Thing Name\n\"{Title}\"\n";

            // Act.
            string[] titles = Reader.ReadThingNames(Name).ToArray();

            // Assert.
            titles.Should().Equal(Title);
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target?").And.Contain("alt=media");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public void ReadThingNames_CsvDownload_UsesNamedColumnAndCleansUpOnEarlyExit()
        {
            // Arrange.
            const string original = "Keep this file";
            string name = CreateLocalFile(Name, original);
            Drive.ListFiles(name, CsvType);
            Drive.Download = $"Thing Name\n\"{Title}\"\nAnother film\n";

            // Act.
            string first = Reader.ReadThingNames(name).First();

            // Assert.
            first.Should().Be(Title);
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target?").And.Contain("alt=media");
            File.ReadAllText(name).Should().Be(original);
            TempEntries.Should().ContainSingle().Which.FullName.Should().Be(name);
        }

        [Fact]
        public void ReadThingNames_Spreadsheet_ExportsCsvAndRemovesItAfterReading()
        {
            // Arrange.
            const string sheet = "Ratings";
            Drive.ListFiles(sheet, SheetType);
            Drive.Download = $"Thing Name\n{Title}\n";

            // Act.
            string[] titles = Reader.ReadThingNames(sheet).ToArray();

            // Assert.
            titles.Should().Equal(Title);
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target/export?").And.Contain("mimeType=text/csv");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public void ReadThingNames_SpreadsheetWithoutHeader_RemovesExportAfterParserError()
        {
            // Arrange.
            Drive.ListFiles(Name, SheetType);
            Drive.Download = "\n";

            // Act.
            var read = () => Reader.ReadThingNames(Name).ToArray();

            // Assert.
            read.Should().ThrowExactly<InvalidDataException>();
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target/export?").And.Contain("mimeType=text/csv");
            TempEntries.Should().BeEmpty();
        }

        [Fact]
        public void ReadThingNames_DownloadRejected_ReturnsNoTitlesAndRemovesPartialFile()
        {
            // Arrange.
            Drive.ListFiles(Name, CsvType);
            Drive.TransferStatus = HttpStatusCode.BadRequest;

            // Act.
            string[] titles = Reader.ReadThingNames(Name).ToArray();

            // Assert.
            Drive.Requests.Should().Be(2);
            Drive.DownloadPath.Should().StartWith("/drive/v3/files/target?").And.Contain("alt=media");
            titles.Should().BeEmpty();
            TempEntries.Should().BeEmpty();
        }

        #endregion
    }
}
