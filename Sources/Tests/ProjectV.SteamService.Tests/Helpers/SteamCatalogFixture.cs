using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using ProjectV.ContractTests;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed class SteamCatalogFixture : IDisposable
    {
        private readonly StubSteamCatalogHandler _handler;
        private readonly HttpClient _transport;

        public SteamApiClient Client { get; }
        public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;
        public CancellationToken Token => _handler.Token;
        public bool RequestCanceled => _handler.RequestCanceled;

        public SteamCatalogFixture(IReadOnlyList<CatalogResponse> responses)
        {
            _handler = new StubSteamCatalogHandler(responses);
            _transport = new HttpClient(_handler);
            try
            {
                _handler.CancelAfter(ContractServer.Timeout);
                Client = new SteamApiClient(CatalogResponse.ApiKey, _transport);
            }
            catch
            {
                _transport.Dispose();
                throw;
            }
        }

        public static SteamCatalogFixture FromFixture(string fixture)
        {
            string body = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture));
            return new SteamCatalogFixture([CatalogResponse.Page(body)]);
        }

        public void Dispose()
        {
            Client.Dispose();
            _transport.Dispose();
        }
    }
}
