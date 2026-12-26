using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks.Dataflow;
using Acolyte.Assertions;
using Gridsum.DataflowEx;

namespace ProjectV.DataPipeline
{
    public sealed class InputtersFlow : Dataflow<string, string>
    {
        private readonly ConcurrentDictionary<string, byte> _filteringSet;

        private readonly Dataflow<string, string> _inputBroadcaster;

        private readonly Dataflow<string, string> _resultTransformer;

        public override ITargetBlock<string> InputBlock => _inputBroadcaster.InputBlock;

        public override ISourceBlock<string> OutputBlock => _resultTransformer.OutputBlock;

        public int MinWordLength { get; } = 2;


        public InputtersFlow(IEnumerable<Func<string, IEnumerable<string>>> inputters)
            : base(PipelineOptions.Default)
        {
            inputters.ThrowIfNull(nameof(inputters));

            _filteringSet = new ConcurrentDictionary<string, byte>();

            _inputBroadcaster = new DataBroadcaster<string>(
                input => input, PipelineOptions.Default
            );

            _resultTransformer = new TransformBlock<string, string>(
                inputtersData => inputtersData
            ).ToDataflow(PipelineOptions.Default);

            InitFlow(inputters);
        }

        public override void Fault(Exception exception)
        {
            base.Fault(exception);
            this.DiscardWaitingItems();
        }

        protected override void CleanUp(Exception dataflowException)
        {
            _filteringSet.Clear();

            base.CleanUp(dataflowException);
        }

        private void InitFlow(IEnumerable<Func<string, IEnumerable<string>>> inputters)
        {
            var inputFlows = inputters.Select(inputter =>
                DataflowUtils.FromDelegate(ReadTrimmedTitles(inputter), PipelineOptions.Default)
            );
            var hasInputters = false;
            foreach (Dataflow<string, string> inputFlow in inputFlows)
            {
                hasInputters = true;
                _inputBroadcaster.LinkTo(inputFlow);
                inputFlow.LinkTo(_resultTransformer, FilterInputData);
                inputFlow.LinkLeftToNull();

                _resultTransformer.RegisterDependency(inputFlow);
                RegisterChild(inputFlow);
            }

            if (!hasInputters)
            {
                _inputBroadcaster.LinkLeftToNull();
                _resultTransformer.RegisterDependency(_inputBroadcaster);
            }

            RegisterChild(_inputBroadcaster);
            RegisterChild(_resultTransformer);
        }

        private static Func<string, IEnumerable<string>> ReadTrimmedTitles(
            Func<string, IEnumerable<string>> inputter)
        {
            return storageName => inputter(storageName)
                .Where(title => !string.IsNullOrWhiteSpace(title))
                .Select(title => title.Trim());
        }

        private bool FilterInputData(string inputtersData)
        {
            return inputtersData.Length > MinWordLength &&
                   _filteringSet.TryAdd(inputtersData, default);
        }
    }
}
