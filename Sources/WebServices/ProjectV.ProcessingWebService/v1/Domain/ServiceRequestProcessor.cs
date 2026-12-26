using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Acolyte.Assertions;
using ProjectV.Configuration;
using ProjectV.DataAccessLayer.Services.Jobs;
using ProjectV.Executors;
using ProjectV.IO.Input.WebService;
using ProjectV.IO.Output.WebService;
using ProjectV.Logging;
using ProjectV.Models.Configuration;
using ProjectV.Models.Internal;
using ProjectV.Models.Internal.Jobs;
using ProjectV.Models.WebServices.Responses;
using ProjectV.TmdbService;

namespace ProjectV.ProcessingWebService.v1.Domain
{
    public sealed class ServiceRequestProcessor : IServiceRequestProcessor
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor(typeof(ServiceRequestProcessor));

        private readonly IJobInfoService _jobInfoService;


        public ServiceRequestProcessor(
            IJobInfoService jobInfoService)
        {
            _jobInfoService = jobInfoService.ThrowIfNull(nameof(jobInfoService));
        }

        #region IServiceRequestProcessor Implementation

        public async Task<ProcessingResponse> ProcessRequest(StartJobDataResponce jobData)
        {
            _logger.Info("Processing request with async processor.");

            var inputTransmitter = new InputTransmitter(jobData.ThingNames);
            var outputTransmitter = new OutputTransmitter();

            var jobInfo = JobInfo.Create(
                name: "Simple Async Job",
                config: GetConfigWithoutKeys(jobData.ConfigurationXml)
            );
            await _jobInfoService.AddAsync(jobInfo);
            AddMissingApiKeys(jobData.ConfigurationXml);

            var simpleExecutor = new SimpleExecutor(jobInfo, executionsNumber: 1, delayTime: TimeSpan.Zero);
            IReadOnlyList<ServiceStatus> resultStatuses = await simpleExecutor.ExecuteAsync(
                jobData, inputTransmitter, outputTransmitter
            );

            ServiceStatus status = resultStatuses.Single();

            _logger.Info($"Final job info: {jobInfo.ToLogString()}");

            IReadOnlyList<IReadOnlyList<RatingDataContainer>> results =
                outputTransmitter.GetResults();

            var response = new ProcessingResponse
            {
                Metadata = new ProcessingResponseMetadata
                {
                    CommonResultsNumber = results.Sum(rating => rating.Count),
                    CommonResultCollectionsNumber = results.Count,
                    ResultStatus = status,
                    OptionalData = CreateOptionalData()
                },
                RatingDataContainers = results
            };

            _logger.Info("Request was successfully processed by async processor.");
            return response;
        }

        #endregion

        private static void AddMissingApiKeys(ConfigurationXml configuration)
        {
            IReadOnlyList<XElement> localCrawlers = ConfigContract.AvailableServices
                .Select(ConfigModule.GetConfigForCrawler)
                .ToList();

            foreach (XElement crawler in configuration.ShellConfig.CrawlersManager.Crawlers)
            {
                IEnumerable<XAttribute> localKeys = localCrawlers
                    .Where(localCrawler => localCrawler.Name == crawler.Name)
                    .Attributes()
                    .Where(IsApiKey);

                foreach (XAttribute localKey in localKeys)
                {
                    // An older configuration service still sends the key.
                    if (string.IsNullOrWhiteSpace(crawler.Attribute(localKey.Name)?.Value))
                    {
                        crawler.SetAttributeValue(localKey.Name, localKey.Value);
                    }
                }
            }
        }

        private static bool IsApiKey(XAttribute attribute)
        {
            return attribute.Name.LocalName.EndsWith("ApiKey", StringComparison.Ordinal);
        }

        private static string GetConfigWithoutKeys(ConfigurationXml configuration)
        {
            XDocument document = XmlConfigCreator.TransformConfigToXDocument(configuration);
            document
                .Descendants()
                .Attributes()
                .Where(IsApiKey)
                .Remove();

            return document.ToString();
        }

        private IReadOnlyDictionary<string, IOptionalData> CreateOptionalData()
        {
            var result = new Dictionary<string, IOptionalData>();
            if (TmdbServiceConfiguration.HasValue)
            {
                result.Add(
                    nameof(TmdbServiceConfiguration),
                    TmdbServiceConfiguration.Configuration
                );
            }

            return result;
        }
    }
}
