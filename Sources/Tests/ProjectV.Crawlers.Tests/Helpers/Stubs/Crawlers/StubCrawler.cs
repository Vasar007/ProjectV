using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.Models.Data;

namespace ProjectV.Crawlers.Tests.Helpers.Stubs.Crawlers
{
    internal sealed class StubCrawler : ICrawler
    {
        private readonly BasicInfo _match;

        public string Tag { get; }
        public Type TypeId { get; } = typeof(BasicInfo);
        public int DisposalCount { get; private set; }
        public bool? OutputResults { get; private set; }

        public StubCrawler(string tag, BasicInfo match)
        {
            Tag = tag;
            _match = match;
        }

        public async IAsyncEnumerable<BasicInfo> GetResponse(string entitiyName, bool outputResults)
        {
            await Task.Yield();
            OutputResults = outputResults;
            if (entitiyName == _match.Title)
            {
                yield return _match;
            }
        }

        public void Dispose()
        {
            ++DisposalCount;
        }
    }
}
