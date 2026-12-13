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
            throw new InvalidOperationException("The selected commands do not start a job.");
        }

        public void Dispose()
        {
        }
    }
}
