using System;
using System.Collections.Generic;
using System.IO;
using Google.Apis.Download;
using Google.Apis.Drive.v3;
using ProjectV.IO.Input.File;
using ProjectV.Logging;
using GoogleDriveData = Google.Apis.Drive.v3.Data;

namespace ProjectV.IO.Input.GoogleDrive
{
    /// <summary>
    /// Concrete implementation of reader part for Google Drive API.
    /// </summary>
    public sealed class GoogleDriveReader : GoogleDriveWorker, IInputter, ITagable
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<GoogleDriveReader>();

        /// <summary>
        /// Used to read downloaded file from Google Drive.
        /// </summary>
        private readonly LocalFileReader _localFileReader;

        #region ITagable Implementation

        /// <inheritdoc />
        public string Tag { get; } = nameof(GoogleDriveReader);

        #endregion


        /// <summary>
        /// Constructor which forwards drive service instance to base class.
        /// </summary>
        /// <param name="driveService">Google drive service instance.</param>
        /// <param name="fileReader">Implementation to read files.</param>
        public GoogleDriveReader(DriveService driveService, IFileReader fileReader)
            : base(driveService)
        {
            _localFileReader = new LocalFileReader(fileReader);
        }

        #region IInputter Implementation

        /// <summary>
        /// Sends request to Google Drive API, downloads file and reads it.
        /// </summary>
        /// <param name="storageName">Storage name on Google Drive with Things names.</param>
        /// <returns>Enumeration of Things names as strings.</returns>
        public IEnumerable<string> ReadThingNames(string storageName)
        {
            if (string.IsNullOrEmpty(storageName))
            {
                return Array.Empty<string>();
            }

            var file = FindFile(storageName);
            return file is null ? Array.Empty<string>() : DownloadAndReadFile(file);
        }

        #endregion

        private IEnumerable<string> DownloadAndReadFile(GoogleDriveData.File file)
        {
            bool export = file.MimeType == SpreadsheetMimeType;
            bool csv = export || file.MimeType == CsvMimeType;
            if (string.IsNullOrWhiteSpace(file.MimeType))
            {
                export = !HasExtensionSafe(file.Name);
                csv = export || file.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
            }
            else if (!csv && !string.Equals(file.MimeType, "text/plain", StringComparison.OrdinalIgnoreCase))
            {
                _logger.Warn("Drive input must be a spreadsheet, CSV or plain text.");
                yield break;
            }

            using var temp = TransferFile.TryCreate(csv);
            if (temp is null || !TryDownloadFile(file.Id, temp.Filename, export))
            {
                yield break;
            }

            foreach (string thingName in _localFileReader.ReadThingNames(temp.Filename))
            {
                yield return thingName;
            }
        }

        private bool TryDownloadFile(string fileId, string filename, bool export)
        {
            try
            {
                using var stream = new FileStream(filename, FileMode.CreateNew, FileAccess.Write);
                IDownloadProgress result = export
                    ? GoogleDriveService.Files.Export(fileId, CsvMimeType).DownloadWithStatus(stream)
                    : GoogleDriveService.Files.Get(fileId).DownloadWithStatus(stream);

                if (result.Status == DownloadStatus.Completed)
                {
                    return true;
                }

                _logger.Warn(result.Exception, "Drive download failed.");
                return false;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Could not download the Drive file.");
                return false;
            }
        }
    }
}
