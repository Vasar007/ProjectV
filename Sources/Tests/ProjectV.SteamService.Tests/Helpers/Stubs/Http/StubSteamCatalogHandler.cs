using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.SteamService.Tests.Helpers.Stubs.Http
{
    internal sealed class StubSteamCatalogHandler : HttpMessageHandler
    {
        private readonly Func<int, CancellationToken, HttpResponseMessage> _respond;

        public List<HttpRequestMessage> Requests { get; } = new();

        public StubSteamCatalogHandler(Func<int, CancellationToken, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        public static HttpResponseMessage Page(string body)
        {
            return new HttpResponseMessage
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            };
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Requests.Add(request);
            return Task.FromResult(_respond(Requests.Count, cancellationToken));
        }
    }
}
