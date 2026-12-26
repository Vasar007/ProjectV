using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.DataPipeline.Tests.Helpers
{
    internal enum FailureScenario
    {
        Search,
        Score,
        SecondInput,
        SecondScore
    }

    internal sealed class FailedSearchFixture
    {
        private readonly TimeSpan _timeout;
        private readonly FailureScenario _scenario;
        private readonly AppraisersFlow _appraisers;
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public DataflowPipeline Pipeline { get; }
        public bool Failed { get; private set; }
        public bool SentLateData { get; private set; }

        public FailedSearchFixture(TimeSpan timeout, FailureScenario scenario)
        {
            _timeout = timeout;
            _scenario = scenario;

            var input = scenario == FailureScenario.SecondInput
                ? new InputtersFlow([ReadTitles, FailInput])
                : new InputtersFlow([ReadTitles]);
            var crawlers = new CrawlersFlow([Search]);
            var score = new Funcotype(FailScore, typeof(BasicInfo));
            _appraisers = scenario == FailureScenario.SecondScore
                ? new AppraisersFlow([score, new Funcotype(LateScore, typeof(BasicInfo))])
                : new AppraisersFlow([score]);
            var output = new OutputtersFlow([]);
            input.LinkTo(crawlers);
            crawlers.LinkTo(_appraisers);
            _appraisers.LinkTo(output);
            Pipeline = new DataflowPipeline(input, output);
        }

        private IEnumerable<string> ReadTitles(string storageName)
        {
            if (_scenario == FailureScenario.SecondInput)
            {
                _started.SetResult();
            }
            else
            {
                yield return storageName;
            }

            if (_scenario == FailureScenario.SecondScore) yield break;

            WaitFor(Pipeline.InputtersFlow.OutputBlock.Completion);
            SentLateData = true;
            foreach (int number in Enumerable.Range(1, 3))
            {
                yield return $"{storageName} late {number}";
            }
        }

        private async IAsyncEnumerable<BasicInfo> Search(string title)
        {
            await Task.Yield();
            if (_scenario == FailureScenario.Search) throw Failure();
            yield return new BasicInfo(1, title, 12, 8.7);
        }

        private IEnumerable<string> FailInput(string storageName)
        {
            WaitFor(_started.Task);
            throw Failure();
        }

        private RatingDataContainer FailScore(BasicInfo item)
        {
            if (_scenario == FailureScenario.SecondScore) WaitFor(_started.Task);
            throw Failure();
        }

        private RatingDataContainer LateScore(BasicInfo item)
        {
            _started.SetResult();
            WaitFor(_appraisers.OutputBlock.Completion);
            SentLateData = true;
            return new RatingDataContainer(item, 7.5, Guid.Empty);
        }

        private InvalidOperationException Failure()
        {
            Failed = true;
            return new InvalidOperationException($"Failed stage: {_scenario}.");
        }

        private void WaitFor(Task task)
        {
            // Wait for the block to close even when it closes with an error.
            if (!Task.WhenAny(task).Wait(_timeout))
            {
                throw new TimeoutException("The expected stage did not finish.");
            }
        }
    }
}
