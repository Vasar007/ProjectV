using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.Core.Tests.Helpers.Stubs.Http
{
    internal sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<int, HttpResponseMessage> _respond;

        public int Attempts { get; private set; }
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public string? Body { get; private set; }

        public StubHttpMessageHandler(Func<int, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            ++Attempts;
            Method = request.Method;
            RequestUri = request.RequestUri;
            if (request.Content is not null)
            {
                Body = await request.Content.ReadAsStringAsync(cancellationToken);
            }

            return _respond(Attempts);
        }
    }
}
