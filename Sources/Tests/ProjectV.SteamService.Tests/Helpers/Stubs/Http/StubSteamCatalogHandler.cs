using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.SteamService.Tests.Helpers.Stubs.Http
{
    internal sealed class StubSteamCatalogHandler : HttpMessageHandler
    {
        private readonly IReadOnlyList<CatalogResponse> _responses;
        private readonly CancellationTokenSource _cancellation = new();

        public List<HttpRequestMessage> Requests { get; } = new();
        public CancellationToken Token => _cancellation.Token;
        public bool RequestCanceled { get; private set; }

        public StubSteamCatalogHandler(IReadOnlyList<CatalogResponse> responses)
        {
            _responses = responses;
        }

        public void CancelAfter(TimeSpan timeout)
        {
            _cancellation.CancelAfter(timeout);
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Requests.Add(request);
            if (Requests.Count > _responses.Count)
            {
                throw new InvalidOperationException("Unexpected catalog request.");
            }

            var reply = _responses[Requests.Count - 1];
            await reply.Release.WaitAsync(cancellationToken);
            if (reply.Cancel)
            {
                _cancellation.Cancel();
                RequestCanceled = cancellationToken.IsCancellationRequested;
                cancellationToken.ThrowIfCancellationRequested();
                throw new InvalidOperationException("The catalog did not forward cancellation.");
            }

            var response = new HttpResponseMessage(reply.Status);
            if (reply.Location is not null)
            {
                response.Headers.Location = reply.Location;
            }
            else if (reply.Status == HttpStatusCode.OK)
            {
                response.Content = new StringContent(reply.Body!, Encoding.UTF8, "application/json");
            }
            else
            {
                response.ReasonPhrase = reply.Body;
                response.Content = new StringContent(reply.Body!);
            }
            return response;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cancellation.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
