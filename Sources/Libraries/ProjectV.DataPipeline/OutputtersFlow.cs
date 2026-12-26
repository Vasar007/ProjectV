using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks.Dataflow;
using Acolyte.Assertions;
using Gridsum.DataflowEx;
using ProjectV.Models.Internal;

namespace ProjectV.DataPipeline
{
    public sealed class OutputtersFlow : Dataflow<RatingDataContainer>
    {
        private readonly ConcurrentBag<RatingDataContainer> _resultList;

        private readonly Dataflow<RatingDataContainer, RatingDataContainer> _inputConsumer;

        public override ITargetBlock<RatingDataContainer> InputBlock => _inputConsumer.InputBlock;

        public IEnumerable<RatingDataContainer> Results => _resultList;


        public OutputtersFlow(IEnumerable<Action<RatingDataContainer>> outputters)
            : base(PipelineOptions.Default)
        {
            outputters.ThrowIfNull(nameof(outputters));

            _resultList = new ConcurrentBag<RatingDataContainer>();

            _inputConsumer = new DataBroadcaster<RatingDataContainer>(appraisersData =>
            {
                _resultList.Add(appraisersData);
                return appraisersData;
            }, PipelineOptions.Default);

            InitFlow(outputters);
        }

        public void Clear()
        {
            _resultList.Clear();
        }

        public override void Fault(Exception exception)
        {
            base.Fault(exception);
            this.DiscardWaitingItems();
        }

        private void InitFlow(IEnumerable<Action<RatingDataContainer>> outputters)
        {
            var outputterFlows = outputters.Select(outputters =>
                DataflowUtils.FromDelegate(outputters, PipelineOptions.Default)
            );
            var hasOutputters = false;
            foreach (Dataflow<RatingDataContainer> outputterFlow in outputterFlows)
            {
                hasOutputters = true;
                _inputConsumer.LinkTo(outputterFlow);

                RegisterChild(outputterFlow);
            }

            if (!hasOutputters)
            {
                _inputConsumer.LinkLeftToNull();
            }

            RegisterChild(_inputConsumer);
        }
    }
}
