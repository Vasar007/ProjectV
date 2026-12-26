using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using ProjectV.Crawlers;
using ProjectV.Models.Data;

namespace ProjectV.Tests.Searches
{
    internal sealed class CrawlerJob : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly CrawlersManager _manager = new(outputResults: false);
        private readonly List<string> _titles = new();
        private readonly Task _processing;
        private readonly Task _collection;

        private CrawlerJob(ICrawler crawler, IEnumerable<string> titles)
        {
            _manager.Add(crawler);
            var flow = _manager.CreateFlow();
            var sink = new ActionBlock<BasicInfo>(thing => _titles.Add(thing.Title));
            flow.OutputBlock.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
            _collection = sink.Completion;
            _processing = flow.ProcessAsync(titles);
        }

        public static CrawlerJob Start(ICrawler crawler, IEnumerable<string> titles)
        {
            return new CrawlerJob(crawler, titles);
        }

        public async Task<IReadOnlyList<string>> GetTitlesAsync()
        {
            await _processing.WaitAsync(Timeout);
            await _collection.WaitAsync(Timeout);
            return _titles;
        }

        public void Dispose()
        {
            _manager.Dispose();
        }
    }
}
