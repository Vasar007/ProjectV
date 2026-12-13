using System.Net.Http;

namespace ProjectV.Core.Tests.Helpers.Stubs.Http
{
    internal sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public string? ClientName { get; private set; }

        public StubHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

        public HttpClient CreateClient(string name)
        {
            ClientName = name;
            return new HttpClient(_handler, disposeHandler: false);
        }
    }
}
