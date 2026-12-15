using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace ProjectV.InputProcessing.Tests.Helpers
{
    internal sealed class InputTitles : IDisposable
    {
        private readonly List<string> _items = new();
        private readonly IDisposable _link;

        public IReadOnlyList<string> Titles => _items;
        public Task Completion { get; }

        public InputTitles(ISourceBlock<string> source)
        {
            var sink = new ActionBlock<string>(_items.Add);
            Completion = sink.Completion;
            _link = source.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
        }

        public void Dispose()
        {
            _link.Dispose();
        }
    }
}
