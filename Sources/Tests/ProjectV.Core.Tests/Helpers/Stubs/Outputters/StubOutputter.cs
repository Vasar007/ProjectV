using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.IO.Output;
using ProjectV.Models.Internal;

namespace ProjectV.Core.Tests.Helpers.Stubs.Outputters
{
    internal sealed class StubOutputter : IOutputter
    {
        internal sealed record SaveAttempt(string StorageName, IReadOnlyList<IReadOnlyList<RatingDataContainer>> Groups);

        private readonly bool _accept;

        public string Tag => nameof(StubOutputter);
        public List<SaveAttempt> Attempts { get; } = new();

        public StubOutputter(bool accept)
        {
            _accept = accept;
        }

        public Task<bool> SaveResults(IReadOnlyList<IReadOnlyList<RatingDataContainer>> results, string storageName)
        {
            Attempts.Add(new SaveAttempt(storageName, results));
            return Task.FromResult(_accept);
        }
    }
}
