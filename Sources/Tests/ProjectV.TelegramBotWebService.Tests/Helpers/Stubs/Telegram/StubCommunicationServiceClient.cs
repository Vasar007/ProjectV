using System;
using System.Threading;
using System.Threading.Tasks;
using Acolyte.Common;
using ProjectV.Core.Services.Clients;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;

namespace ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram
{
    internal sealed class StubCommunicationServiceClient : ICommunicationServiceClient
    {
        public ProcessingResponse? Response { get; init; }
        public ErrorResponse? Error { get; set; }
        public StartJobParamsRequest? StartedJob { get; private set; }

        public StubCommunicationServiceClient()
        {
        }

        public Task<Result<TokenResponse, ErrorResponse>> LoginAsync(
            LoginRequest login,
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("The selected commands do not require a login.");
        }

        public Task<Result<ProcessingResponse, ErrorResponse>> StartJobAsync(
            StartJobParamsRequest jobParams,
            CancellationToken cancellationToken = default)
        {
            if (Error is not null)
            {
                return Task.FromResult<Result<ProcessingResponse, ErrorResponse>>(Result.Error(Error));
            }

            if (Response is null)
            {
                throw new InvalidOperationException("The selected commands do not start a job.");
            }

            StartedJob = jobParams;
            return Task.FromResult<Result<ProcessingResponse, ErrorResponse>>(Result.Ok(Response));
        }

        public void Dispose()
        {
        }
    }
}
