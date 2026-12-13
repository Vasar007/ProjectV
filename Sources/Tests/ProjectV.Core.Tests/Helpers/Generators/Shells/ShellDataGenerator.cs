using ProjectV.Appraisers;
using ProjectV.Crawlers;
using ProjectV.IO.Input;
using ProjectV.IO.Output;

namespace ProjectV.Core.Tests.Helpers.Generators.Shells
{
    internal sealed class ShellDataGenerator
    {
        public static ShellDataGenerator Instance { get; } = new();

        private ShellDataGenerator()
        {
        }

        public Shell CreateShell()
        {
            return CreateShell(
                CreateInputManager(), CreateCrawlersManager(), CreateAppraisersManager(), CreateOutputManager()
            );
        }

        public Shell CreateShell(
            InputManager input,
            CrawlersManager crawlers,
            AppraisersManager appraisers,
            OutputManager output)
        {
            return new Shell(input, crawlers, appraisers, output, boundedCapacity: 1);
        }

        public InputManager CreateInputManager()
        {
            return new InputManager("input");
        }

        public CrawlersManager CreateCrawlersManager()
        {
            return new CrawlersManager(outputResults: true);
        }

        public AppraisersManager CreateAppraisersManager()
        {
            return new AppraisersManager(outputResults: false);
        }

        public OutputManager CreateOutputManager()
        {
            return new OutputManager("output");
        }
    }
}
