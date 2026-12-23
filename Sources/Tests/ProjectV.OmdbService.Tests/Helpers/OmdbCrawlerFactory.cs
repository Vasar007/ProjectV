using System;
using System.Reflection;
using ProjectV.Crawlers.Movie.Omdb;

namespace ProjectV.OmdbService.Tests.Helpers
{
    internal static class OmdbCrawlerFactory
    {
        private static readonly FieldInfo ClientField = typeof(OmdbCrawler).GetField(
            "_omdbClient",
            BindingFlags.Instance | BindingFlags.NonPublic
        ) ?? throw new MissingFieldException(nameof(OmdbCrawler), "_omdbClient");

        public static OmdbCrawler Create(IOmdbClient client)
        {
            // The crawler exposes no base URL. Replace the client before its first request.
            var crawler = new OmdbCrawler(OmdbFixture.ApiKey);
            try
            {
                var original = (IOmdbClient) ClientField.GetValue(crawler)!;
                ClientField.SetValue(crawler, client);
                original.Dispose();
                return crawler;
            }
            catch
            {
                client.Dispose();
                crawler.Dispose();
                throw;
            }
        }
    }
}
