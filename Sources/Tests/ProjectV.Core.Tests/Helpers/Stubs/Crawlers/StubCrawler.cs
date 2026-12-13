using System;
using System.Collections.Generic;
using ProjectV.Crawlers;
using ProjectV.Models.Data;

namespace ProjectV.Core.Tests.Helpers.Stubs.Crawlers
{
    internal sealed class StubCrawler : ICrawler
    {
        public string Tag => nameof(StubCrawler);
        public Type TypeId => typeof(BasicInfo);
        public int DisposalCount { get; private set; }

        public StubCrawler()
        {
        }

        public IAsyncEnumerable<BasicInfo> GetResponse(string entitiyName, bool outputResults)
        {
            throw new NotSupportedException();
        }

        public void Dispose()
        {
            ++DisposalCount;
        }
    }
}
