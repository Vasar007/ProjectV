using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using Acolyte.Assertions;
using Acolyte.Exceptions;
using Acolyte.Linq;
using Gridsum.DataflowEx;
using ProjectV.Logging;
using ProjectV.Models.Data;

namespace ProjectV.DataPipeline
{
    public sealed class CrawlersFlow : Dataflow<string, BasicInfo>
    {
        private static readonly ILogger _logger = LoggerFactory.CreateLoggerFor<CrawlersFlow>();

        private readonly Dataflow<string, string> _inputBroadcaster;

        private readonly Dataflow<BasicInfo, BasicInfo> _resultConsumer;

        public override ITargetBlock<string> InputBlock => _inputBroadcaster.InputBlock;

        public override ISourceBlock<BasicInfo> OutputBlock => _resultConsumer.OutputBlock;


        public CrawlersFlow(IEnumerable<Func<string, IAsyncEnumerable<BasicInfo>>> crawlers)
            : this(crawlers.ThrowIfNull(nameof(crawlers)).Select(crawler => new CrawlerSearch(crawler)))
        {
        }

        internal CrawlersFlow(IEnumerable<CrawlerSearch> crawlers)
            : base(PipelineOptions.Default)
        {
            crawlers.ThrowIfNull(nameof(crawlers));

            _inputBroadcaster = new DataBroadcaster<string>(
                filteredData => filteredData, PipelineOptions.Default
            );

            _resultConsumer = new TransformBlock<BasicInfo, BasicInfo>(
                crawlersData => crawlersData
            ).ToDataflow(PipelineOptions.Default);

            InitFlow(crawlers);
        }

        public override void Fault(Exception exception)
        {
            base.Fault(exception);
            this.DiscardWaitingItems();
        }

        private static IPropagatorBlock<string, BasicInfo> CreateSearchBlock(CrawlerSearch crawler)
        {
            var searches = new TransformManyBlock<string, BasicInfo>(
                entity => CollectResultsAsync(StartSearch(crawler.Start, entity)),
                new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = crawler.MaxParallelSearches }
            );
            if (crawler.AcceptResult is null) return searches;

            // The search block emits results in input order. If two titles find the same movie,
            // keep the first title even when its reply arrives last.
            var distinct = new TransformManyBlock<BasicInfo, BasicInfo>(
                movie => crawler.AcceptResult(movie) ? new[] { movie } : Array.Empty<BasicInfo>()
            );
            searches.LinkTo(distinct, new DataflowLinkOptions { PropagateCompletion = true });
            return DataflowBlock.Encapsulate(searches, distinct);
        }

        private void InitFlow(IEnumerable<CrawlerSearch> crawlers)
        {
            var hasCrawlers = false;
            foreach (CrawlerSearch crawler in crawlers)
            {
                hasCrawlers = true;
                var crawlerFlow = CreateSearchBlock(crawler).ToDataflow(PipelineOptions.Default);
                _inputBroadcaster.LinkTo(crawlerFlow);
                crawlerFlow.LinkTo(_resultConsumer);
                // A failed peer closes the unbounded consumer before other crawlers return.
                crawlerFlow.OutputBlock.LinkTo(DataflowBlock.NullTarget<BasicInfo>());

                _resultConsumer.RegisterDependency(crawlerFlow);
                RegisterChild(crawlerFlow);
            }

            if (!hasCrawlers)
            {
                _inputBroadcaster.LinkLeftToNull();
                _resultConsumer.RegisterDependency(_inputBroadcaster);
            }

            RegisterChild(_inputBroadcaster);
            RegisterChild(_resultConsumer);
        }

        // A dataflow block drops the item without an error if its delegate is canceled.
        private static IAsyncEnumerable<BasicInfo> StartSearch(
            Func<string, IAsyncEnumerable<BasicInfo>> crawler, string entity)
        {
            try
            {
                return crawler(entity);
            }
            catch (OperationCanceledException ex)
            {
                throw new TaskFaultedException("Crawler failed to start the search.", ex);
            }
        }

        private static async Task<IEnumerable<BasicInfo>> CollectResultsAsync(IAsyncEnumerable<BasicInfo> results)
        {
            try
            {
                return await results.AsEnumerableAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Crawler failed to return the results.");

                throw new TaskFaultedException("Crawler failed to return the results.", ex);
            }
        }
    }
}
