using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using ProjectV.Models.Data;

namespace ProjectV.DataPipeline.Tests.Helpers
{
    internal sealed class CrawlersFlowFixture : IDisposable
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly string _title;
        private readonly string _failure;
        private readonly TimeSpan _timeout;
        private readonly IDisposable _link;

        public CrawlersFlow Flow { get; }

        public CrawlersFlowFixture(string title, string failure, TimeSpan timeout)
        {
            _title = title;
            _failure = failure;
            _timeout = timeout;
            Flow = new CrawlersFlow([FailAfterPeerStarts, ReturnLateMatch]);
            _link = Flow.OutputBlock.LinkTo(DataflowBlock.NullTarget<BasicInfo>());
        }

        public void ReleaseLateMatch()
        {
            _release.TrySetResult();
        }

        public void Dispose()
        {
            ReleaseLateMatch();
            _link.Dispose();
        }

        private async IAsyncEnumerable<BasicInfo> FailAfterPeerStarts(string title)
        {
            await _started.Task.WaitAsync(_timeout);
            if (title == _title)
            {
                throw new InvalidOperationException(_failure);
            }

            yield break;
        }

        private async IAsyncEnumerable<BasicInfo> ReturnLateMatch(string title)
        {
            _started.TrySetResult();
            await _release.Task.WaitAsync(_timeout);
            yield return new BasicInfo(1, title, 12, 7.5);
        }
    }
}
