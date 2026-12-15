using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Google.Apis.Drive.v3;
using Google.Apis.Upload;
using ProjectV.Communication;
using ProjectV.IO.Output.File;
using ProjectV.Logging;
using ProjectV.Models.Internal;
using GoogleDriveData = Google.Apis.Drive.v3.Data;

namespace ProjectV.IO.Output.GoogleDrive
{
    /// <summary>
    /// Concrete implementation of writer part for Google Drive API.
    /// </summary>
    public sealed class GoogleDriveWriter : GoogleDriveWorker, IOutputter, ITagable
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<GoogleDriveWriter>();

        /// <summary>
        /// Maximum file size for an update, in bytes.
        /// </summary>
        private static readonly int _maxFileLength = 10_000_000;

        /// <summary>
        /// Writes the CSV data for the upload.
        /// </summary>
        private readonly LocalFileWriterAsync _localFileWriter;

        #region ITagable Implementation

        /// <inheritdoc />
        public string Tag { get; } = nameof(GoogleDriveWriter);

        #endregion


        /// <summary>
        /// Constructor which forwards drive service instance to base class.
        /// </summary>
        public GoogleDriveWriter(DriveService driveService)
            : base(driveService)
        {
            _localFileWriter = new LocalFileWriterAsync();
        }

        #region IOutputter Implementation

        /// <summary>
        /// Saves results to Google Drive file.
        /// </summary>
        /// <param name="results">Results to save.</param>
        /// <param name="storageName">Storage name to write on Google Drive.</param>
        /// <returns>True if saving was successful, false otherwise.</returns>
        /// <remarks>
        /// This method creates and deletes temporary file to store appraised content.
        /// </remarks>
        public async Task<bool> SaveResults(
            IReadOnlyList<IReadOnlyList<RatingDataContainer>> results, string storageName)
        {
            if (string.IsNullOrEmpty(storageName))
            {
                return false;
            }

            using var temp = TransferFile.TryCreate(csv: true);
            if (temp is null || !await _localFileWriter.SaveResults(results, temp.Filename))
            {
                _logger.Warn($"Results for \"{storageName}\" have not been saved.");
                return false;
            }

            try
            {
                return UploadOrUpdate(temp.Filename, storageName);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, $"An error occurred during uploading \"{storageName}\".");
                GlobalMessageHandler.OutputMessage("An error occurred during uploading " +
                                                   $"\"{storageName}\" : {ex}");
                return false;
            }
        }

        #endregion

        /// <summary>
        /// Separate callback which is used in response processing when progress changed.
        /// </summary>
        /// <param name="progress">Reporting upload progress.</param>
        private static void Upload_ProgressChanged(IUploadProgress progress)
        {
            _logger.Info($"{progress.Status} {progress.BytesSent}");
            GlobalMessageHandler.OutputMessage($"{progress.Status} {progress.BytesSent}");
        }

        /// <summary>
        /// Separate callback which is used in response processing when response received.
        /// </summary>
        /// <param name="file">The meta data for file.</param>
        private static void Upload_ResponseReceived(GoogleDriveData.File file)
        {
            _logger.Info($"\"{file.Name}\" was uploaded successfully.");
            GlobalMessageHandler.OutputMessage($"\"{file.Name}\" was uploaded successfully.");
        }

        private bool UploadOrUpdate(string path, string storageName)
        {
            var existing = FindFile(storageName);
            if (existing is not null && existing.MimeType is not (CsvMimeType or SpreadsheetMimeType))
            {
                _logger.Warn("Drive updates require a CSV file or a Google spreadsheet.");
                return false;
            }

            using var stream = System.IO.File.OpenRead(path);
            if (existing is not null && stream.Length > _maxFileLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(stream),
                    stream.Length,
                    $"File size {stream.Length} exceeds the 10 MB limit for updates."
                );
            }

            // Drive can import CSV into a spreadsheet. The media itself is always CSV.
            string defaultType = HasExtensionSafe(storageName) ? CsvMimeType : SpreadsheetMimeType;
            var metadata = new GoogleDriveData.File
            {
                Name = existing?.Name ?? storageName,
                MimeType = existing?.MimeType ?? defaultType,
            };
            ResumableUpload<GoogleDriveData.File, GoogleDriveData.File> request = existing is null
                ? GoogleDriveService.Files.Create(metadata, stream, CsvMimeType)
                : GoogleDriveService.Files.Update(metadata, existing.Id, stream, CsvMimeType);

            request.ProgressChanged += Upload_ProgressChanged;
            request.ResponseReceived += Upload_ResponseReceived;
            return request.Upload().Status == UploadStatus.Completed;
        }
    }
}
