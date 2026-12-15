using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.DataPipeline.Tests.Helpers
{
    internal readonly record struct RatingSample(string Title, double Score, Guid RatingId);

    internal sealed class PipelineFixture
    {
        private readonly RatingSample _first;
        private readonly RatingSample _second;

        public static InputtersFlow EmptyInput => new([]);
        public static OutputtersFlow EmptyOutput => new([]);

        public BasicInfo FirstMatch { get; }
        public BasicInfo SecondMatch { get; }
        public ConcurrentBag<string> SearchQueries { get; } = new();
        public ConcurrentBag<BasicInfo> RatedMatches { get; } = new();
        public IReadOnlyList<ConcurrentBag<RatingDataContainer>> Destinations { get; }
        public DataflowPipeline Pipeline { get; }

        public PipelineFixture(RatingSample first, RatingSample second, int destinationCount)
        {
            _first = first;
            _second = second;
            FirstMatch = new BasicInfo(1, first.Title, 12, voteAverage: 8.7);
            SecondMatch = new BasicInfo(2, second.Title, 30, voteAverage: 6.25);

            var input = new InputtersFlow([name => [name]]);
            var crawlers = new CrawlersFlow([Search]);
            var appraisers = new AppraisersFlow([new Funcotype(Rate, typeof(BasicInfo))]);
            Destinations = Enumerable.Range(0, destinationCount).Select(_ => new ConcurrentBag<RatingDataContainer>()).ToArray();
            var output = new OutputtersFlow(Destinations.Select(items => new Action<RatingDataContainer>(items.Add)));
            input.LinkTo(crawlers);
            crawlers.LinkTo(appraisers);
            appraisers.LinkTo(output);
            Pipeline = new DataflowPipeline(input, output);
        }

        private async IAsyncEnumerable<BasicInfo> Search(string name)
        {
            SearchQueries.Add(name);
            if (name == _first.Title)
            {
                yield return FirstMatch;
                await Task.Yield();
                yield return SecondMatch;
            }
        }

        private RatingDataContainer Rate(BasicInfo item)
        {
            RatedMatches.Add(item);
            var sample = item.Title == _first.Title ? _first : _second;
            return new RatingDataContainer(item, sample.Score, sample.RatingId);
        }
    }
}
