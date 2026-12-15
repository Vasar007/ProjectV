using ProjectV.OutputProcessing.Tests.Helpers.Stubs.Outputters;

namespace ProjectV.OutputProcessing.Tests.Helpers
{
    internal sealed class OutputDestinations
    {
        public StubOutputter First { get; }
        public StubOutputter Last { get; }
        public StubOutputter Removed { get; } = new(success: false);

        public OutputDestinations(bool firstSucceeded, bool lastSucceeded)
        {
            First = new StubOutputter(firstSucceeded);
            Last = new StubOutputter(lastSucceeded);
        }
    }
}
