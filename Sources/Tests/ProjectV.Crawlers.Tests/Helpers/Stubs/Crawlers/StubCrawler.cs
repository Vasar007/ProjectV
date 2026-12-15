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

        public StubCrawler(int id, string title)
        {
            Tag = $"Crawler {id}";
            _match = new BasicInfo(id, title, 50, 8.25);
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
