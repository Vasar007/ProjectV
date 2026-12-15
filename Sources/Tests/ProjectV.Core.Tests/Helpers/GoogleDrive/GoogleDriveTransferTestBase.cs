using System;
using System.IO;
using AwesomeAssertions;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using ProjectV.Communication;
using ProjectV.Core.Tests.Helpers.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Http;
using ProjectV.IO.Input.File;
using ProjectV.IO.Input.GoogleDrive;
using ProjectV.IO.Output.GoogleDrive;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Core.Tests.Helpers.GoogleDrive
{
    public abstract class GoogleDriveTransferTestBase : IDisposable
    {
        private readonly string _variable = OperatingSystem.IsWindows() ? "TMP" : "TMPDIR";
        private readonly string? _previousTemp;
        private readonly MessageHandlerScope _messages;
        private readonly DirectoryInfo _temp;
        private readonly DriveService _service;

        private protected StubDriveHandler Drive { get; }
        protected GoogleDriveReader Reader { get; }
        protected GoogleDriveWriter Writer { get; }
        protected FileInfo[] StagedFiles { get; private set; } = [];
        protected string TempPath => _temp.FullName;
        protected FileSystemInfo[] TempEntries => _temp.GetFileSystemInfos();

        protected GoogleDriveTransferTestBase()
        {
            _previousTemp = Environment.GetEnvironmentVariable(_variable);
            _temp = Directory.CreateTempSubdirectory();
            try
            {
                _messages = new MessageHandlerScope(new ConsoleMessageHandler(setUnicode: false));
                Environment.SetEnvironmentVariable(_variable, TempPath);
                Drive = new StubDriveHandler
                {
                    OnUpload = () => StagedFiles = _temp.GetFiles("*", SearchOption.AllDirectories),
                };
                _service = new DriveService(new BaseClientService.Initializer
                {
                    HttpClientFactory = Drive,
                    GZipEnabled = false,
                });
                Writer = new GoogleDriveWriter(_service);
                Reader = new GoogleDriveReader(_service, new SimpleFileReader());
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            try
            {
                if (_service is null)
                {
                    Drive?.Dispose();
                }
                else
                {
                    _service.Dispose();
                }
            }
            finally
            {
                try
                {
                    using (_messages)
                    {
                        Environment.SetEnvironmentVariable(_variable, _previousTemp);
                    }
                }
                finally
                {
                    _temp.Delete(recursive: true);
                }
            }
        }

        #region Helper Methods

        protected string CreateLocalFile(string name, string content)
        {
            string path = Path.Combine(TempPath, name);
            File.WriteAllText(path, content);
            return path;
        }

        protected static RatingDataContainer[][] CreateResults(string title, double rating)
        {
            var item = new BasicInfo(1, title, 20, voteAverage: 5);
            return [[new RatingDataContainer(item, rating, Guid.Empty)]];
        }

        protected void AssertUploadMetadata(string name, string mimeType)
        {
            Drive.Metadata.GetProperty("name").GetString().Should().Be(name);
            Drive.Metadata.GetProperty("mimeType").GetString().Should().Be(mimeType);
        }

        protected void AssertNoUpload(string name)
        {
            Drive.Query.Should().Contain(name);
            Drive.UploadMethod.Should().BeNull();
            Drive.UploadedCsv.Should().BeNull();
        }

        #endregion
    }
}
