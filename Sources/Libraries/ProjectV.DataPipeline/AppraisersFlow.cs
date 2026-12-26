using System;
using System.Collections.Generic;
using System.Threading.Tasks.Dataflow;
using Acolyte.Assertions;
using Gridsum.DataflowEx;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.DataPipeline
{
    public sealed class AppraisersFlow : Dataflow<BasicInfo, RatingDataContainer>
    {
        private readonly Dataflow<BasicInfo, BasicInfo> _inputConsumer;

        private readonly Dataflow<RatingDataContainer, RatingDataContainer> _resultConsumer;

        public override ITargetBlock<BasicInfo> InputBlock => _inputConsumer.InputBlock;

        public override ISourceBlock<RatingDataContainer> OutputBlock =>
            _resultConsumer.OutputBlock;


        public AppraisersFlow(IEnumerable<Funcotype> appraisers)
            : base(PipelineOptions.Default)
        {
            appraisers.ThrowIfNull(nameof(appraisers));

            _inputConsumer = new DataBroadcaster<BasicInfo>(
                crawlersData => crawlersData, PipelineOptions.Default
            );

            _resultConsumer = new TransformBlock<RatingDataContainer, RatingDataContainer>(
                appraisedData => appraisedData
            ).ToDataflow(PipelineOptions.Default);

            InitFlow(appraisers);
        }

        public override void Fault(Exception exception)
        {
            base.Fault(exception);
            this.DiscardWaitingItems();
        }

        private void InitFlow(IEnumerable<Funcotype> appraisers)
        {
            var hasAppraisers = false;
            foreach (Funcotype appraiser in appraisers)
            {
                hasAppraisers = true;
                // Filter each copy so that every compatible appraiser receives the item.
                var appraiserFlow = new TransformManyBlock<BasicInfo, RatingDataContainer>(
                    info => appraiser.DataType.IsInstanceOfType(info)
                        ? new[] { appraiser.Func(info) }
                        : Array.Empty<RatingDataContainer>()
                ).ToDataflow(PipelineOptions.Default);

                _inputConsumer.LinkTo(appraiserFlow);
                appraiserFlow.LinkTo(_resultConsumer);

                _resultConsumer.RegisterDependency(appraiserFlow);
                RegisterChild(appraiserFlow);
            }

            if (!hasAppraisers)
            {
                _inputConsumer.LinkLeftToNull();
                _resultConsumer.RegisterDependency(_inputConsumer);
            }

            RegisterChild(_inputConsumer);
            RegisterChild(_resultConsumer);
        }
    }
}
