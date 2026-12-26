using System;
using System.Collections.Generic;
using System.Net.Http;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Game.Steam;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Storages;
using ProjectV.SteamService.Tests.Helpers.Stubs;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed class SteamCrawlerFixture : IDisposable
    {
        private readonly StubSteamCatalogHandler _handler;
        private readonly StubSteamCatalogHandler _nextHandler;

        public ContractServer Server { get; }
        public SteamCrawler Crawler { get; }

        // A crawler of another job with its own client and the same catalog.
        public SteamCrawler NextCrawler { get; }

        public SteamAppsStorage Storage { get; } = new();
        public StubTimeProvider Time { get; } = new();
        public IReadOnlyList<HttpRequestMessage> Requests => _handler.Requests;
        public IReadOnlyList<HttpRequestMessage> NextRequests => _nextHandler.Requests;

        public SteamCrawlerFixture(
            IReadOnlyList<CatalogResponse> responses,
            IReadOnlyList<CatalogResponse>? nextResponses = null
        )
        {
            Server = ContractServer.Start(
                SteamDetailsFixture.DetailsRequest(730, "RU", SteamResponseLanguage.English),
                "app-detail-success.json"
            );
            SteamApiClient? client = null;
            SteamApiClient? nextClient = null;
            try
            {
                var catalog = new SteamCatalog(Storage, Time);
                _handler = new StubSteamCatalogHandler(responses);
                client = SteamTestClient.Create(_handler, Server);
                Crawler = new SteamCrawler(client, catalog);
                _nextHandler = new StubSteamCatalogHandler(nextResponses ?? []);
                nextClient = SteamTestClient.Create(_nextHandler, Server);
                NextCrawler = new SteamCrawler(nextClient, catalog);
            }
            catch
            {
                client?.Dispose();
                nextClient?.Dispose();
                Server.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            using (Server)
            using (Crawler)
            {
                NextCrawler.Dispose();
            }
        }
    }
}
