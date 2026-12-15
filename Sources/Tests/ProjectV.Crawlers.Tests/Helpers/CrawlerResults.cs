using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using ProjectV.Models.Data;

namespace ProjectV.Crawlers.Tests.Helpers
{
    internal sealed class CrawlerResults : IDisposable
    {
        private readonly List<int> _items = new();
        private readonly IDisposable _link;

        public IReadOnlyList<int> ThingIds => _items;
        public Task Completion { get; }

        public CrawlerResults(ISourceBlock<BasicInfo> source)
        {
            var sink = new ActionBlock<BasicInfo>(item => _items.Add(item.ThingId));
            Completion = sink.Completion;
            _link = source.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
        }

        public void Dispose()
        {
            _link.Dispose();
        }
    }
}
