using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectV.DataPipeline.Tests.Helpers
{
    internal sealed class InputtersFlowFixture : IDisposable
    {
        public InputtersFlow Flow { get; }
        public FlowOutput<string> Output { get; }

        public InputtersFlowFixture(string[][] sources)
        {
            var inputters = sources.Select(titles => new Func<string, IEnumerable<string>>(_ => titles));
            Flow = new InputtersFlow(inputters);
            Output = new FlowOutput<string>(Flow.OutputBlock);
        }

        public void Dispose()
        {
            Output.Dispose();
        }
    }
}
