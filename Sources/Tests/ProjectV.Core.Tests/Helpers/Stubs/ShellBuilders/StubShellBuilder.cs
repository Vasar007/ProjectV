using System.Collections.Generic;
using ProjectV.Core.ShellBuilders;

namespace ProjectV.Core.Tests.Helpers.Stubs.ShellBuilders
{
    internal sealed class StubShellBuilder : IShellBuilder
    {
        private readonly Shell _result;

        public List<string> Calls { get; } = new();

        public StubShellBuilder(Shell result)
        {
            _result = result;
        }

        public void Reset()
        {
            Calls.Add(nameof(Reset));
        }

        public void BuildMessageHandler()
        {
            Calls.Add(nameof(BuildMessageHandler));
        }

        public void BuildInputManager()
        {
            Calls.Add(nameof(BuildInputManager));
        }

        public void BuildCrawlersManager()
        {
            Calls.Add(nameof(BuildCrawlersManager));
        }

        public void BuildAppraisersManager()
        {
            Calls.Add(nameof(BuildAppraisersManager));
        }

        public void BuildOutputManager()
        {
            Calls.Add(nameof(BuildOutputManager));
        }

        public Shell GetResult()
        {
            Calls.Add(nameof(GetResult));
            return _result;
        }
    }
}
