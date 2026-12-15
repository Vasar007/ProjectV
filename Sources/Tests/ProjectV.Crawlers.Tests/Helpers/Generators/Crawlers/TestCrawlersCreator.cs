using System;
using ProjectV.Crawlers.Tests.Helpers.Stubs.Crawlers;

namespace ProjectV.Crawlers.Tests.Helpers.Generators.Crawlers
{
    internal static class TestCrawlersCreator
    {
        public static CrawlersManager CreateManager()
        {
            return new CrawlersManager(outputResults: false);
        }

        public static StubCrawler CreateCrawler(int id, string title)
        {
            return new StubCrawler(id, title);
        }

        public static StubFailingCrawler CreateFailingCrawler(Exception failure, bool failDuringEnumeration)
        {
            return new StubFailingCrawler(failure, failDuringEnumeration);
        }
    }
}
