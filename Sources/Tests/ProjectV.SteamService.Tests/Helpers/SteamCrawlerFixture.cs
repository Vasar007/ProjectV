using System;
using System.Collections.Generic;
using System.Net.Http;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Game.Steam;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Storages;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed class SteamCrawlerFixture : IDisposable
    {
        private readonly StubSteamCatalogHandler _handler;

        public ContractServer Server { get; }
        public SteamCrawler Crawler { get; }
        public SteamAppsStorage Storage { get; } = new();
        public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;

        public SteamCrawlerFixture(IReadOnlyList<CatalogResponse> responses)
        {
            Server = ContractServer.Start(
                SteamDetailsFixture.DetailsRequest(730, "RU", SteamResponseLanguage.English),
                "app-detail-success.json"
            );
            SteamApiClient? client = null;
            try
            {
                _handler = new StubSteamCatalogHandler(responses);
                client = SteamCatalogFixture.CreateClient(_handler, Server);
                Crawler = new SteamCrawler(client, Storage);
            }
            catch
            {
                client?.Dispose();
                Server.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            using (Server)
            {
                Crawler.Dispose();
            }
        }
    }
}
