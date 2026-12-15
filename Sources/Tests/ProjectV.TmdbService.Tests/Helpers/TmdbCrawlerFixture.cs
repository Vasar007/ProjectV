using System;
using System.Reflection;
using ProjectV.ContractTests;
using ProjectV.Crawlers.Movie.Tmdb;

namespace ProjectV.TmdbService.Tests.Helpers
{
    internal sealed class TmdbCrawlerFixture : IDisposable
    {
        private static readonly FieldInfo ConfigurationField = typeof(TmdbServiceConfiguration).GetField(
            "_configuration",
            BindingFlags.Static | BindingFlags.NonPublic
        ) ?? throw new MissingFieldException(nameof(TmdbServiceConfiguration), "_configuration");

        private static readonly FieldInfo ClientField = typeof(TmdbCrawler).GetField(
            "_tmdbClient",
            BindingFlags.Instance | BindingFlags.NonPublic
        ) ?? throw new MissingFieldException(nameof(TmdbCrawler), "_tmdbClient");

        private readonly object? _previousConfiguration = ConfigurationField.GetValue(null);

        public ContractServer Server { get; }
        public TmdbCrawler Crawler { get; }
        public TmdbCrawler NextCrawler { get; }

        public TmdbCrawlerFixture(string title, string partialTitle, string sharedResponse)
        {
            Server = TmdbFixture.StartConfigurationServer();
            try
            {
                ConfigurationField.SetValue(null, null);
                Server.AddResponse(TmdbFixture.Search(title), sharedResponse);
                Server.AddResponse(TmdbFixture.Search(partialTitle), sharedResponse);
                Crawler = CreateCrawler();
                NextCrawler = CreateCrawler();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int SearchesFor(string title)
        {
            return Server.CountRequests(TmdbFixture.Search(title));
        }

        public void Dispose()
        {
            using (Server)
            {
                try
                {
                    using (Crawler)
                    {
                        NextCrawler?.Dispose();
                    }
                }
                finally
                {
                    ConfigurationField.SetValue(null, _previousConfiguration);
                }
            }
        }

        private TmdbCrawler CreateCrawler()
        {
            // The crawler exposes no base URL. Replace the client before its first request.
            var crawler = new TmdbCrawler(TmdbFixture.ApiKey, maxRetryCount: 0);
            try
            {
                var original = (ITmdbClient) ClientField.GetValue(crawler)!;
                var local = TmdbFixture.CreateClient(Server);
                try
                {
                    ClientField.SetValue(crawler, local);
                }
                catch
                {
                    local.Dispose();
                    throw;
                }
                original.Dispose();
                return crawler;
            }
            catch
            {
                crawler.Dispose();
                throw;
            }
        }
    }
}
