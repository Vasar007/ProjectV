using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using ProjectV.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Http;
using ProjectV.Core.Tests.TestCases;
using ProjectV.IO.Input.File;
using ProjectV.IO.Input.GoogleDrive;
using ProjectV.IO.Output.GoogleDrive;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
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
    public sealed class GoogleDriveTransferTests : IDisposable
    {
        private const string Name = "Film.ratings.csv";
        private const string Title = "Solaris";
        private const string SheetType = "application/vnd.google-apps.spreadsheet";
        private const string CsvType = "text/csv";
        private const string NextPage = "more";

        // The shell sets the handler, but the public setter cannot restore a null value.
        private static readonly PropertyInfo Handler = typeof(GlobalMessageHandler).GetProperty(
            "MessageHandler",
            BindingFlags.Static | BindingFlags.NonPublic
        )!;

        private readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory();
        private readonly string _variable = OperatingSystem.IsWindows() ? "TMP" : "TMPDIR";
        private readonly string? _previousTemp;
        private readonly object? _previousHandler = Handler.GetValue(null);

        public GoogleDriveTransferTests()
        {
            _previousTemp = Environment.GetEnvironmentVariable(_variable);
            GlobalMessageHandler.SetMessageHangler(new ConsoleMessageHandler(setUnicode: false));
            Environment.SetEnvironmentVariable(_variable, _temp.FullName);
        }

        public void Dispose()
        {
            Environment.SetEnvironmentVariable(_variable, _previousTemp);
            Handler.SetValue(null, _previousHandler);
            _temp.Delete(recursive: true);
        }

        #region SaveResults Tests

        [Fact]
        public async Task SaveResults_OnlySimilarNames_CreatesCsvWithFullName()
        {
            // Arrange.
            const string name = @"../O'Brien\Film.ratings.csv";
            FileInfo[] stagedFiles = [];
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(name + ".bak", CsvType),
                OnUpload = () => stagedFiles = _temp.GetFiles("*", SearchOption.AllDirectories),
            };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), name);

            // Assert.
            saved.Should().BeTrue();
            handler.Query.Should().Contain(@"'../O\'Brien\\Film.ratings.csv'");
            handler.UploadMethod.Should().Be(HttpMethod.Post);
            handler.UploadPath.Should().Be("/upload/drive/v3/files");
            var staged = stagedFiles.Should().ContainSingle().Which;
            staged.Directory!.Parent!.FullName.Should().Be(_temp.FullName);
            AssertUpload(handler, name, CsvType);
        }

        [Fact]
        public async Task SaveResults_FullNameMatchesIgnoringCase_UpdatesOnlyThatFileWithCsvContent()
        {
            // Arrange.
            string existing = Name.ToUpperInvariant();
            var handler = new StubDriveHandler
            {
                FirstPage = JsonSerializer.Serialize(new { nextPageToken = NextPage }),
                Listing = CreateListing(existing, SheetType),
            };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            saved.Should().BeTrue();
            handler.UploadMethod.Should().Be(HttpMethod.Patch);
            handler.PageToken.Should().Be(NextPage);
            handler.UploadPath.Should().Be("/upload/drive/v3/files/target");
            AssertUpload(handler, existing, SheetType);
        }

        [Fact]
        public async Task SaveResults_ExistingCsvWithoutExtension_UpdatesAsCsv()
        {
            // Arrange.
            const string name = "Ratings";
            var handler = new StubDriveHandler { Listing = CreateListing(name, CsvType) };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), name);

            // Assert.
            saved.Should().BeTrue();
            handler.UploadMethod.Should().Be(HttpMethod.Patch);
            handler.UploadPath.Should().Be("/upload/drive/v3/files/target");
            AssertUpload(handler, name, CsvType);
        }

        [Fact]
        public async Task SaveResults_DuplicateNamesOnSamePage_RejectsBothFiles()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(Name, CsvType, otherName: Name),
            };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            AssertNoUpload(handler, saved, requests: 1);
        }

        [Fact]
        public async Task SaveResults_DuplicateNameOnNextPage_RejectsBothFiles()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                FirstPage = CreateFirstPage(),
                Listing = CreateListing(Name.ToUpperInvariant(), CsvType),
            };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            handler.PageToken.Should().Be(NextPage);
            AssertNoUpload(handler, saved, requests: 2);
        }

        [Fact]
        public async Task SaveResults_ListFailsAfterMatch_DoesNotUpload()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                FirstPage = CreateFirstPage(),
                ListingStatus = HttpStatusCode.BadRequest,
                Listing = """{"error":{"code":400,"message":"Invalid page"}}""",
            };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            handler.PageToken.Should().Be(NextPage);
            AssertNoUpload(handler, saved, requests: 2);
        }

        [Fact]
        public async Task SaveResults_IncompleteSearch_DoesNotCreateFile()
        {
            // Arrange.
            var handler = new StubDriveHandler { Listing = """{"incompleteSearch":true,"files":[]}""" };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            AssertNoUpload(handler, saved, requests: 1);
            handler.Fields.Should().Contain("incompleteSearch");
        }

        [Fact]
        public async Task SaveResults_UnknownTargetType_DoesNotReplaceContent()
        {
            // Arrange.
            var handler = new StubDriveHandler { Listing = CreateListing(Name, mimeType: null) };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            AssertNoUpload(handler, saved, requests: 1);
        }

        [Fact]
        public async Task SaveResults_PdfWithCsvName_DoesNotReplaceContent()
        {
            // Arrange.
            var handler = new StubDriveHandler { Listing = CreateListing(Name, "application/pdf") };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            AssertNoUpload(handler, saved, requests: 1);
        }

        [Fact]
        public async Task SaveResults_UploadRejected_ReturnsFalseAndRemovesCsv()
        {
            // Arrange.
            var handler = new StubDriveHandler { TransferStatus = HttpStatusCode.BadRequest };
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);

            // Act.
            bool saved = await writer.SaveResults(CreateResults(), Name);

            // Assert.
            saved.Should().BeFalse();
            handler.UploadMethod.Should().Be(HttpMethod.Post);
            AssertUpload(handler, Name, CsvType);
        }

        [Fact]
        public async Task SaveResults_InvalidRow_RemovesPartialFileBeforeAnyRequest()
        {
            // Arrange.
            var handler = new StubDriveHandler();
            using var service = CreateService(handler);
            var writer = new GoogleDriveWriter(service);
            var results = CreateResults();
            results[0][0] = null!;

            // Act.
            bool saved = await writer.SaveResults(results, Name);

            // Assert.
            saved.Should().BeFalse();
            handler.Requests.Should().Be(0);
            AssertClean();
        }

        #endregion

        #region ReadThingNames Tests

        [Theory]
        [ClassData(typeof(DriveCsvNameCases))]
        public void ReadThingNames_CsvWithoutCsvExtension_DownloadsAndParsesCsv(TestCase<string> name)
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(name.Value, CsvType),
                Download = $"Thing Name\n\"{Title}\"\n",
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            string[] titles = reader.ReadThingNames(name.Value).ToArray();

            // Assert.
            AssertDownload(handler);
            titles.Should().Equal(Title);
            AssertClean();
        }

        [Fact]
        public void ReadThingNames_PdfWithCsvName_SkipsTheDownload()
        {
            // Arrange.
            var handler = new StubDriveHandler { Listing = CreateListing(Name, "application/pdf") };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            var titles = reader.ReadThingNames(Name).ToArray();

            // Assert.
            titles.Should().BeEmpty();
            handler.Requests.Should().Be(1);
            AssertClean();
        }

        [Fact]
        public void ReadThingNames_PlainTextWithCsvName_UsesTextReader()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(Name, "text/plain"),
                Download = $"Title\n{Title}\n",
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            string[] titles = reader.ReadThingNames(Name).ToArray();

            // Assert.
            titles.Should().Equal(Title);
            AssertDownload(handler);
            AssertClean();
        }

        [Fact]
        public void ReadThingNames_MissingType_UsesCsvExtension()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(Name, mimeType: null),
                Download = $"Thing Name\n\"{Title}\"\n",
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            string[] titles = reader.ReadThingNames(Name).ToArray();

            // Assert.
            titles.Should().Equal(Title);
            AssertDownload(handler);
            AssertClean();
        }

        [Fact]
        public void ReadThingNames_CsvDownload_UsesNamedColumnAndCleansUpOnEarlyExit()
        {
            // Arrange.
            string name = Path.Combine(_temp.FullName, Name);
            const string original = "Keep this file";
            File.WriteAllText(name, original);
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(name, CsvType),
                Download = $"Thing Name\n\"{Title}\"\nAnother film\n",
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            string first = reader.ReadThingNames(name).First();

            // Assert.
            first.Should().Be(Title);
            AssertDownload(handler);
            File.ReadAllText(name).Should().Be(original);
            _temp.GetFileSystemInfos().Should().ContainSingle().Which.FullName.Should().Be(name);
        }

        [Fact]
        public void ReadThingNames_Spreadsheet_ExportsCsvAndRemovesItAfterReading()
        {
            // Arrange.
            const string sheet = "Ratings";
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(sheet, SheetType),
                Download = $"Thing Name\n{Title}\n",
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            string[] titles = reader.ReadThingNames(sheet).ToArray();

            // Assert.
            titles.Should().Equal(Title);
            AssertExport(handler);
        }

        [Fact]
        public void ReadThingNames_SpreadsheetWithoutHeader_RemovesExportAfterParserError()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(Name, SheetType),
                Download = "\n",
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            var read = () => reader.ReadThingNames(Name).ToArray();

            // Assert.
            read.Should().ThrowExactly<InvalidDataException>();
            AssertExport(handler);
        }

        [Fact]
        public void ReadThingNames_DownloadRejected_ReturnsNoTitlesAndRemovesPartialFile()
        {
            // Arrange.
            var handler = new StubDriveHandler
            {
                Listing = CreateListing(Name, CsvType),
                TransferStatus = HttpStatusCode.BadRequest,
            };
            using var service = CreateService(handler);
            var reader = new GoogleDriveReader(service, new SimpleFileReader());

            // Act.
            string[] titles = reader.ReadThingNames(Name).ToArray();

            // Assert.
            handler.Requests.Should().Be(2);
            AssertDownload(handler);
            titles.Should().BeEmpty();
            AssertClean();
        }

        #endregion

        #region Helper Methods

        private static DriveService CreateService(StubDriveHandler handler)
        {
            var initializer = new BaseClientService.Initializer
            {
                HttpClientFactory = handler,
                GZipEnabled = false,
            };
            return new DriveService(initializer);
        }

        private static string CreateFirstPage()
        {
            return JsonSerializer.Serialize(new
            {
                nextPageToken = NextPage,
                files = new[] { new { id = "first", name = Name, mimeType = CsvType } },
            });
        }

        private static string CreateListing(string name, string? mimeType, string otherName = "Film.ratings")
        {
            var listing = new
            {
                files = new[]
                {
                    new { id = "other", name = otherName, mimeType },
                    new { id = "target", name, mimeType },
                },
            };
            return JsonSerializer.Serialize(listing);
        }

        private static RatingDataContainer[][] CreateResults()
        {
            var item = new BasicInfo(1, Title, 20, voteAverage: 5);
            return [[new RatingDataContainer(item, 8, Guid.Empty)]];
        }

        private void AssertNoUpload(StubDriveHandler handler, bool saved, int requests)
        {
            saved.Should().BeFalse();
            handler.Query.Should().Contain(Name);
            handler.Requests.Should().Be(requests);
            handler.UploadMethod.Should().BeNull();
            handler.UploadedCsv.Should().BeNull();
            AssertClean();
        }

        private void AssertUpload(StubDriveHandler handler, string name, string mimeType)
        {
            handler.Metadata.GetProperty("name").GetString().Should().Be(name);
            handler.Metadata.GetProperty("mimeType").GetString().Should().Be(mimeType);
            handler.ContentType.Should().Be(CsvType);
            handler.UploadedCsv.Should().Contain($"\"{Title}\",8");
            AssertClean();
        }

        private static void AssertDownload(StubDriveHandler handler)
        {
            handler.DownloadPath.Should().StartWith("/drive/v3/files/target?").And.Contain("alt=media");
        }

        private void AssertExport(StubDriveHandler handler)
        {
            handler.DownloadPath.Should().StartWith("/drive/v3/files/target/export?").And.Contain("mimeType=text/csv");
            AssertClean();
        }

        private void AssertClean()
        {
            _temp.GetFileSystemInfos().Should().BeEmpty();
        }

        #endregion
    }
}
