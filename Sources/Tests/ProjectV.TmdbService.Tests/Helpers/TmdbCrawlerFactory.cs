using System;
using System.Reflection;
using ProjectV.Crawlers.Movie.Tmdb;

namespace ProjectV.TmdbService.Tests.Helpers
{
    internal static class TmdbCrawlerFactory
    {
        private static readonly FieldInfo ClientField = typeof(TmdbCrawler).GetField(
            "_tmdbClient",
            BindingFlags.Instance | BindingFlags.NonPublic
        ) ?? throw new MissingFieldException(nameof(TmdbCrawler), "_tmdbClient");

        public static TmdbCrawler Create(ITmdbClient client)
        {
            // The crawler exposes no base URL. Replace the client before its first request.
            var crawler = new TmdbCrawler(TmdbFixture.ApiKey, maxRetryCount: 0);
            try
            {
                var original = (ITmdbClient) ClientField.GetValue(crawler)!;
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
