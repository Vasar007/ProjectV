using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using ProjectV.ContractTests;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed class SteamCatalogFixture : IDisposable
    {
        private readonly StubSteamCatalogHandler _handler;

        public SteamApiClient Client { get; }
        public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;
        public CancellationToken Token => _handler.Token;
        public bool RequestCanceled => _handler.RequestCanceled;

        public SteamCatalogFixture(IReadOnlyList<CatalogResponse> responses)
        {
            _handler = new StubSteamCatalogHandler(responses);
            Client = CreateClient(_handler, server: null);
        }

        internal static SteamApiClient CreateClient(StubSteamCatalogHandler handler, ContractServer? server)
        {
            try
            {
                handler.CancelAfter(ContractServer.Timeout);
                return new SteamApiClient(SteamDetailsFixture.CreateConfig(server), handler);
            }
            catch
            {
                handler.Dispose();
                throw;
            }
        }

        public static SteamCatalogFixture FromFixture(string fixture)
        {
            string body = ContractServer.ReadFixture(fixture);
            return new SteamCatalogFixture([CatalogResponse.Page(body)]);
        }

        public void Dispose()
        {
            Client.Dispose();
        }
    }
}
