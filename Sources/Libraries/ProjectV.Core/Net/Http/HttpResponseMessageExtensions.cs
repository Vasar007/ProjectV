using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Assertions;
using Acolyte.Common;
using Newtonsoft.Json;
using ProjectV.Logging;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.Core.Net.Http
{
    public static class HttpResponseMessageExtensions
    {
        public static Task<Result<TResponse, ErrorResponse>> ReadContentAsAsync<TResponse>(
           this HttpResponseMessage response, ILogger logger)
           where TResponse : class
        {
            return response.ReadContentAsAsync<TResponse>(
                logger,
                continueOnCapturedContext: false,
                cancellationToken: CancellationToken.None
            );
        }

        public static async Task<Result<TResponse, ErrorResponse>> ReadContentAsAsync<TResponse>(
           this HttpResponseMessage response, ILogger logger, bool continueOnCapturedContext,
           CancellationToken cancellationToken)
           where TResponse : class
        {
            response.ThrowIfNull(nameof(response));
            logger.ThrowIfNull(nameof(logger));

            var requestUri = response.RequestMessage?.RequestUri;
            var statusCode = ((int) response.StatusCode).ToString();
            string responseDetails = $"[{response.ReasonPhrase}] (code: {statusCode})";

            if (response.IsSuccessStatusCode)
            {
                logger.Info($"Got a success status code from '{requestUri}': {responseDetails}.");
                var result = await response.Content.ReadAsAsync<TResponse>(cancellationToken)
                    .ConfigureAwait(continueOnCapturedContext);

                return Result.Ok(result);
            }

            logger.Error($"Got an error status code from '{requestUri}': {responseDetails}.");

            string body = await response.Content.ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(continueOnCapturedContext);

            var details = ReadErrorBody(body);
            string? code = details?.ErrorCode;
            string? message = details?.ErrorMessage;
            if (details?.Metadata?.ResultStatus is ServiceStatus status && status != ServiceStatus.Ok)
            {
                code = status.ToString();
                message = $"The job ended with status '{status}'.";
            }
            else if (string.IsNullOrWhiteSpace(message))
            {
                // Middleware returns ErrorDetails. Model validation returns ProblemDetails.
                message = details?.StatusCode == (int) response.StatusCode ? details.Message : details?.Title;
            }

            string fallback = string.IsNullOrWhiteSpace(response.ReasonPhrase)
                ? $"HTTP {statusCode}"
                : response.ReasonPhrase;
            return Result.Error(new ErrorResponse
            {
                ErrorCode = string.IsNullOrWhiteSpace(code) ? statusCode : code,
                ErrorMessage = string.IsNullOrWhiteSpace(message) ? fallback : message,
            });
        }

        private static ErrorBody? ReadErrorBody(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<ErrorBody>(body);
            }
            catch (JsonException)
            {
                // A proxy can return text or HTML. Use the HTTP status instead.
                return null;
            }
        }

        private sealed class ErrorBody : BaseResponse
        {
            public int? StatusCode { get; set; }
            public string? Message { get; set; }
            public string? Title { get; set; }
            public JobMetadata? Metadata { get; set; }
        }

        private sealed class JobMetadata
        {
            public ServiceStatus? ResultStatus { get; set; }
        }
    }
}
