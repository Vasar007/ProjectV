using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

namespace ProjectV.DataPipeline.Tests.Helpers
{
    internal sealed class FlowOutput<T> : IDisposable
    {
        private readonly List<T> _items = new();
        private readonly ActionBlock<T> _sink;
        private readonly IDisposable _link;

        public FlowOutput(ISourceBlock<T> source)
        {
            _sink = new ActionBlock<T>(_items.Add);
            _link = source.LinkTo(_sink, new DataflowLinkOptions { PropagateCompletion = true });
        }

        public async Task<IReadOnlyList<T>> CollectAsync(Task processing, TimeSpan timeout)
        {
            await Task.WhenAll(processing, _sink.Completion).WaitAsync(timeout);
            return _items;
        }

        public void Dispose()
        {
            _link.Dispose();
        }
    }
}
