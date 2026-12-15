using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using ProjectV.Models.Internal;

namespace ProjectV.Appraisers.Tests.Helpers
{
    internal sealed class AppraisalResults : IDisposable
    {
        private readonly List<RatingDataContainer> _items = new();
        private readonly IDisposable _link;
        private readonly Task _completion;

        public AppraisalResults(ISourceBlock<RatingDataContainer> source)
        {
            var sink = new ActionBlock<RatingDataContainer>(_items.Add);
            _completion = sink.Completion;
            _link = source.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
        }

        public async Task<IReadOnlyList<RatingDataContainer>> CollectAsync(Task processing, TimeSpan timeout)
        {
            // Wait for the last rating so that a late duplicate cannot escape the assertion.
            await Task.WhenAll(processing, _completion).WaitAsync(timeout);
            return _items;
        }

        public void Dispose()
        {
            _link.Dispose();
        }
    }
}
