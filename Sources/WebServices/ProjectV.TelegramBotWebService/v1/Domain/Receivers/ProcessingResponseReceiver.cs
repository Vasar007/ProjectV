using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using ProjectV.Core.Services.Clients;
using ProjectV.Logging;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Requests;
using ProjectV.TelegramBotWebService.v1.Domain.Bot;

namespace ProjectV.TelegramBotWebService.v1.Domain.Receivers
{
    public sealed class ProcessingResponseReceiver : IProcessingResponseReceiver
    {
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor<ProcessingResponseReceiver>();

        private readonly ICommunicationServiceClient _serviceClient;


        public ProcessingResponseReceiver(
            ICommunicationServiceClient serviceClient)
        {
            _serviceClient = serviceClient.ThrowIfNull(nameof(serviceClient));
        }

        #region IDisposable Implementation

        /// <summary>
        /// Boolean flag used to show that object has already been disposed.
        /// </summary>
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;

            _serviceClient.Dispose();

            _disposed = true;
        }

        #endregion

        #region IProcessingResponseReceiver Implementation

        public Task ScheduleRequestAsync(IBotService botService, long chatId,
            StartJobParamsRequest jobParams, CancellationToken cancellationToken)
        {
            // Tricky code to send request in additional thread and transmit response to user.
            // Need to schedule task because our service should send response to Telegram.
            // Otherwise Telegram will retry to send event again until service send a response.
            return Task.Run(
                () => ScheduleRequestImplementation(botService, chatId, jobParams, cancellationToken),
                cancellationToken
            );
        }

        #endregion

        private async Task ScheduleRequestImplementation(IBotService botService, long chatId,
            StartJobParamsRequest jobParams, CancellationToken cancellationToken)
        {
            _logger.Info("Trying to send request to ProjectV service.");

            try
            {
                var result = await _serviceClient.StartJobAsync(jobParams, cancellationToken);

                if (!result.IsSuccess || result.Ok?.Metadata?.ResultStatus != ServiceStatus.Ok)
                {
                    // A job can fail even when the service returned a response.
                    string errorMessage = result.IsSuccess
                        ? "The rating job failed."
                        : GetProcessingErrorMessage(result.Error?.ErrorMessage ?? "Unknown error.");
                    _logger.Error(errorMessage);
                    await botService.SendMessageAsync(
                        chatId: chatId,
                        text: $"Cannot process request. Error: {errorMessage}",
                        cancellationToken: cancellationToken
                    );
                    return;
                }

                var converted = ConvertResultsToDict(result.Ok!.RatingDataContainers);

                _logger.Info("Got response. Output message to Telegram chat.");

                string response = CreateResponseMessage(converted, jobParams.ThingNames);
                foreach (string message in SplitResponse(response))
                {
                    await botService.SendMessageAsync(
                        chatId: chatId,
                        text: message,
                        cancellationToken: cancellationToken
                    );
                }

                _logger.Info("Request was processed.");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Exception occurred during data processing request.");
                await botService.SendMessageAsync(
                    chatId: chatId,
                    text: $"Cannot process request. Error: {ex.Message}",
                    cancellationToken: cancellationToken
                );
            }
        }

        private static string GetProcessingErrorMessage(string errorDetails)
        {
            const string errorMessageFormat = "Processing request to service failed: {0}{1}";

            if (errorDetails.EndsWith('.'))
            {
                return string.Format(errorMessageFormat, errorDetails, string.Empty);
            }

            return string.Format(errorMessageFormat, errorDetails, ".");
        }

        private static IReadOnlyDictionary<(int ThingId, string Title), IList<double>> ConvertResultsToDict(
            IReadOnlyList<IReadOnlyList<RatingDataContainer>> results)
        {
            // Different works can have the same title, for example a film and its remake.
            var converted = new Dictionary<(int ThingId, string Title), IList<double>>();
            foreach (IReadOnlyList<RatingDataContainer> rating in results)
            {
                foreach (RatingDataContainer ratingDataContainer in rating)
                {
                    var work = (ratingDataContainer.DataHandler.ThingId, ratingDataContainer.DataHandler.Title);
                    if (converted.TryGetValue(work, out IList<double>? ratingValues))
                    {
                        ratingValues.Add(ratingDataContainer.RatingValue);
                    }
                    else
                    {
                        converted.Add(work, new List<double> { ratingDataContainer.RatingValue });
                    }
                }
            }

            return converted;
        }

        private static string CreateResponseMessage(
            IReadOnlyDictionary<(int ThingId, string Title), IList<double>> converted,
            IReadOnlyList<string> requestedTitles)
        {
            if (converted.Count == 0)
            {
                return "No ratings were found for the requested titles.";
            }

            var stringBuilder = new StringBuilder(1000);
            stringBuilder.AppendLine("Results:");
            foreach (var (work, value) in converted)
            {
                stringBuilder.AppendLine(work.Title + " — " + string.Join("| ", value));
            }

            // The response does not name the missing titles. Two titles can also lead to one work.
            int requestedCount = requestedTitles
                .Where(title => !string.IsNullOrWhiteSpace(title))
                .Select(title => title.Trim())
                .Distinct()
                .Count();
            if (converted.Count < requestedCount)
            {
                stringBuilder.AppendLine(
                    $"Titles in the request: {requestedCount}. Works with a rating: {converted.Count}."
                );
            }

            return stringBuilder.ToString();
        }

        private static IEnumerable<string> SplitResponse(string text)
        {
            const int messageLimit = 4096;
            int headerEnd = text.IndexOf('\n');
            int start = 0;
            while (text.Length - start > messageLimit)
            {
                int end = start + messageLimit;
                int lineBreak = text.LastIndexOf('\n', end - 1, messageLimit);
                if (lineBreak > headerEnd)
                {
                    end = lineBreak + 1;
                }
                else
                {
                    // Keep the final newline with its rating and both halves of a surrogate pair together.
                    end = Math.Min(end, text.Length - Environment.NewLine.Length - 1);
                    if (char.IsSurrogatePair(text, end - 1))
                    {
                        --end;
                    }
                }

                yield return text[start..end];
                start = end;
            }

            yield return text[start..];
        }
    }
}
