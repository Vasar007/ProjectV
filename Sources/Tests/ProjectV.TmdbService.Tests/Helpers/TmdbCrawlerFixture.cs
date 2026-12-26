using System;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Movie.Tmdb;

namespace ProjectV.TmdbService.Tests.Helpers
{
    internal sealed class TmdbCrawlerFixture : IDisposable
    {
        private readonly TmdbConfigurationScope _configuration = new();

        public ContractServer Server { get; }
        public TmdbCrawler Crawler { get; }
        public TmdbCrawler NextCrawler { get; }

        public TmdbCrawlerFixture(string title, string partialTitle, string sharedResponse)
            : this(TmdbFixture.StartConfigurationServer(), title, partialTitle, sharedResponse)
        {
        }

        private TmdbCrawlerFixture(ContractServer server, string title, string partialTitle, string sharedResponse)
        {
            Server = server;
            try
            {
                Server.AddResponse(TmdbFixture.Search(title), sharedResponse);
                Server.AddResponse(TmdbFixture.Search(partialTitle), sharedResponse);
                Crawler = TmdbCrawlerFactory.Create(TmdbFixture.CreateClient(Server));
                NextCrawler = TmdbCrawlerFactory.Create(TmdbFixture.CreateClient(Server));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static TmdbCrawlerFixture WithoutConfiguration(string title, string response)
        {
            var server = ContractServer.Start(TmdbFixture.Search(title), response);
            return new TmdbCrawlerFixture(server, title, title, response);
        }

        public void AddConfiguration()
        {
            Server.AddResponse(TmdbFixture.Configuration(), "configuration-success.json");
        }

        public int SearchesFor(string title)
        {
            return Server.CountRequests(TmdbFixture.Search(title));
        }

        public void Dispose()
        {
            using (_configuration)
            using (Server)
            using (Crawler)
            {
                NextCrawler?.Dispose();
            }
        }
    }
}
