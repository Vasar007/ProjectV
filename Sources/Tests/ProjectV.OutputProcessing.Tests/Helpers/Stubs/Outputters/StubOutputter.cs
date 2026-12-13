using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.IO.Output;
using ProjectV.Models.Internal;

namespace ProjectV.OutputProcessing.Tests.Helpers.Stubs.Outputters
{
    internal sealed class StubOutputter : IOutputter
    {
        private readonly bool _success;

        public string Tag { get; } = nameof(StubOutputter);
        public int SaveCount { get; private set; }

        public StubOutputter(bool success)
        {
            _success = success;
        }

        public Task<bool> SaveResults(IReadOnlyList<IReadOnlyList<RatingDataContainer>> results, string storageName)
        {
            ++SaveCount;
            return Task.FromResult(_success);
        }
    }
}
