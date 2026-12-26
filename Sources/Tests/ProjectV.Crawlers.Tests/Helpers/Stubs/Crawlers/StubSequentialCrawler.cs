using System;
using System.Collections.Generic;
using ProjectV.Models.Data;
using ProjectV.Tests.Searches;

namespace ProjectV.Crawlers.Tests.Helpers.Stubs.Crawlers
{
    internal sealed class StubSequentialCrawler : ICrawler
    {
        private readonly OverlapCounter _search = new();

        public string Tag => nameof(StubSequentialCrawler);
        public Type TypeId => typeof(BasicInfo);
        public int MaxOpenSearches => _search.MaxOpenSearches;

        public StubSequentialCrawler()
        {
        }

        public IAsyncEnumerable<BasicInfo> GetResponse(string entitiyName, bool outputResults)
        {
            return _search.SearchAsync(entitiyName);
        }

        public void Dispose()
        {
        }
    }
}
