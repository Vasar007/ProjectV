using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Game.Steam;
using ProjectV.SteamService.Storages;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;
using WireMock.RequestBuilders;
using static ProjectV.SteamService.Tests.Helpers.Stubs.Http.CatalogResponse;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed class SteamCrawlerFixture : IDisposable
    {
        private readonly StubSteamCatalogHandler _handler;
        private readonly HttpClient _transport;

        public ContractServer Server { get; }
        public SteamCrawler Crawler { get; }
        public SteamAppsStorage Storage { get; } = new();
        public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;
        public bool HasDefaultKeyHeader => _transport.DefaultRequestHeaders.Contains(KeyHeader);

        public SteamCrawlerFixture(IReadOnlyList<CatalogResponse> responses)
        {
            Server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/api/appdetails").WithParam("appids", "730")
                    .WithHeader(headers => !headers.Keys.Contains(KeyHeader, StringComparer.OrdinalIgnoreCase))
                    .WithUrl(url => !url.Contains(ApiKey, StringComparison.Ordinal)),
                "app-detail-success.json"
            );
            SteamApiClient? client = null;
            try
            {
                _handler = new StubSteamCatalogHandler(responses);
                _transport = new HttpClient(_handler);
                client = new SteamApiClient(SteamDetailsFixture.CreateConfig(Server, ApiKey), _transport);
                Crawler = new SteamCrawler(client, Storage);
            }
            catch
            {
                client?.Dispose();
                _transport?.Dispose();
                Server.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            using (Server)
            using (_transport)
            {
                Crawler.Dispose();
            }
        }
    }
}
