using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using static ProjectV.SteamService.Tests.Helpers.Stubs.Http.CatalogResponse;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed class SteamRedirectFixture : IDisposable
    {
        private readonly WireMockServer _server;

        public SteamApiClient Client { get; }
        public HttpRequestMessage RequestMessage { get; }
        public IEnumerable<string?> Paths => _server.LogEntries.Select(entry => entry.RequestMessage?.Path);

        public SteamRedirectFixture(string path, string location)
        {
            _server = WireMockServer.Start("http://127.0.0.1:0");
            try
            {
                _server.Given(Request.Create().UsingGet().WithPath(path))
                    .RespondWith(Response.Create().WithStatusCode(302).WithHeader("Location", location));
                RequestMessage = new HttpRequestMessage(HttpMethod.Get, $"{_server.Url}{path}");
                RequestMessage.Headers.Add(KeyHeader, ApiKey);
                // Only the production transport can prove that redirects stay disabled.
                Client = new SteamApiClient(ApiKey);
            }
            catch
            {
                RequestMessage?.Dispose();
                _server.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            using (_server)
            using (RequestMessage)
            {
                Client.Dispose();
            }
        }
    }
}
