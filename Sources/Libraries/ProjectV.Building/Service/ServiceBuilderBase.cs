using System;
using System.IO;
using System.Threading;
using Acolyte.Assertions;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using ProjectV.Logging;

namespace ProjectV.Building.Service
{
    /// <summary>
    /// Contains identifiers to create proper type of components.
    /// </summary>
    public abstract class ServiceBuilderBase
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<ServiceBuilderBase>();

        /// <summary>
        /// Attribute value for console message handler.
        /// </summary>
        protected const string _consoleMessageHandlerParameterName = "ConsoleMessageHandler";

        /// <summary>
        /// Attribute value for local file handlers.
        /// </summary>
        protected const string _localFileParameterName = "LocalFile";

        /// <summary>
        /// Attribute value for Google Drive handlers.
        /// </summary>
        protected const string _googleDriveParameterName = "GoogleDrive";

        /// <summary>
        /// Attribute value for TMDb crawler.
        /// </summary>
        protected const string _tmdbCrawlerParameterName = "TmdbCrawler";

        /// <summary>
        /// Attribute value for OMDb crawler.
        /// </summary>
        protected const string _omdbCrawlerParameterName = "OmdbCrawler";

        /// <summary>
        /// Attribute value for Steam crawler.
        /// </summary>
        protected const string _steamCrawlerParameterName = "SteamCrawler";

        /// <summary>
        /// Attribute value for TMDb appraiser.
        /// </summary>
        protected const string _appraiserTmdbParameterName = "TmdbAppraiser";

        /// <summary>
        /// Attribute value for OMDb appraiser.
        /// </summary>
        protected const string _appraiserOmdbParameterName = "OmdbAppraiser";

        /// <summary>
        /// Attribute value for Steam appraiser.
        /// </summary>
        protected const string _steamAppraiserParameterName = "SteamAppraiser";

        /// <summary>
        /// Attribute value for basic info repository.
        /// </summary>
        protected const string _basicInfoRepositoryParameterName = "BasicInfoRepository";

        /// <summary>
        /// Attribute value for basic info repository.
        /// </summary>
        protected const string _tmdbMovieRepositoryParameterName = "TmdbMovieRepository";

        /// <summary>
        /// Attribute name for message handler.
        /// </summary>
        protected static readonly string _messageHandlerTypeParameterName = "MessageHandlerType";

        /// <summary>
        /// Attribute name for flag which represents changing default encoding of message handler.
        /// </summary>
        protected static readonly string _setUnicodeParameterName =
            "ConsoleMessageHandlerSetUnicode";

        /// <summary>
        /// Attribute name for inputters to define instance of file reader.
        /// </summary>
        protected static readonly string _fileReaderParameterName = "FileReader";

        /// <summary>
        /// Attribute name for API key of TMDb crawler.
        /// </summary>
        protected static readonly string _tmdbApiKeyParameterName = "TmdbApiKey";

        /// <summary>
        /// Attribute name for number of maximum attempts to retry for TMDb crawler.
        /// </summary>
        protected static readonly string _tmdbMaxRetryCountParameterName = "TmdbMaxRetryCount";

        /// <summary>
        /// Attribute name for API key of OMDb crawler.
        /// </summary>
        protected static readonly string _omdbApiKeyParameterName = "OmdbApiKey";

        /// <summary>
        /// Attribute name for API key of TMDb crawler.
        /// </summary>
        protected static readonly string _steamApiKeyParameterName = "SteamApiKey";

        /// <summary>
        /// Provides thread-safe service to interact with Google Drive.
        /// </summary>
        protected static readonly Lazy<DriveService> _lazyDriveService = new(
            GetOrCreateDriveService,
            LazyThreadSafetyMode.PublicationOnly // The other modes also cache an exception.
        );
        protected static DriveService DriveService => _lazyDriveService.Value;

        /// <summary>
        /// Allows only one sign-in at a time.
        /// </summary>
        private static readonly object _driveServiceLock = new();

        /// <summary>
        /// Drive service of the first successful sign-in.
        /// </summary>
        private static DriveService? _driveService;

        /// <summary>
        /// Attribute value for simple file reader.
        /// </summary>
        private const string _simpleFileReaderParameterName = "Simple";

        /// <summary>
        /// Attribute value for filter file reader.
        /// </summary>
        private const string _filterFileReaderParameterName = "Filter";


        /// <summary>
        /// Initializes base class.
        /// </summary>
        protected ServiceBuilderBase()
        {
        }

        /// <summary>
        /// Creates file reader instance depend on parameter value (could be read from 
        /// config file or XML document).
        /// </summary>
        /// <param name="fileReaderName">Name of the file reader class to create.</param>
        /// <returns>Fully initialized instance of file reader class.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="fileReaderName" /> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="fileReaderName" /> isn't specified in method.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="fileReaderName" /> presents empty string.
        /// </exception>
        protected static IO.Input.File.IFileReader CreateFileReader(string fileReaderName)
        {
            fileReaderName.ThrowIfNullOrEmpty(nameof(fileReaderName));

            _logger.Info("Creating async file reader.");

            return fileReaderName switch
            {
                _simpleFileReaderParameterName => new IO.Input.File.SimpleFileReader(),

                _filterFileReaderParameterName => new IO.Input.File.FilterFileReader(),

                _ => throw new ArgumentOutOfRangeException(
                        nameof(fileReaderName), fileReaderName,
                        "Couldn't recognize file reader type."
                    )
            };
        }

        private static DriveService GetOrCreateDriveService()
        {
            lock (_driveServiceLock)
            {
                return _driveService ??= CreateDriveService();
            }
        }

        /// <summary>
        /// Creates Google Drive Service instance with default parameters.
        /// </summary>
        /// <returns>Initialized Drive Service instance.</returns>
        /// <remarks>
        /// There is no need to create more than one instance of <see cref="Google.Apis.Drive.v3.DriveService" /> class.
        /// </remarks>
        private static DriveService CreateDriveService()
        {
            _logger.Info("Creating Google Drive service.");

            // A file dialog can change the current folder of the process.
            const string credentialsFilename = "credentials.json";
            string folder = Directory.GetCurrentDirectory();
            if (!File.Exists(Path.Combine(folder, credentialsFilename)))
            {
                folder = AppContext.BaseDirectory;
            }

            UserCredential credential;
            string credentialsPath = Path.Combine(folder, credentialsFilename);
            using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
            {
                // The folder token.json stores the user's access and refresh tokens, and is created
                // automatically when the authorization flow completes for the first time.
                string credPath = Path.Combine(folder, "token.json");
                credential = GoogleWebAuthorizationBroker.AuthorizeAsync(
                    GoogleClientSecrets.FromStream(stream).Secrets,
                    IO.GoogleDriveWorker.Scopes,
                    IO.GoogleDriveWorker.ApplicationName,
                    CancellationToken.None,
                    new FileDataStore(credPath, true)
                ).GetAwaiter().GetResult();

                _logger.Info($"Credential file saved to: \"{credPath}\".");
            }

            // Create Drive API service.
            return new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = IO.GoogleDriveWorker.ApplicationName
            });
        }
    }
}
