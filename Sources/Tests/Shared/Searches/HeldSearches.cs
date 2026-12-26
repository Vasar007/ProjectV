using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.Tests.Searches
{
    internal sealed class HeldSearches
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly SemaphoreSlim _started = new(0);
        private readonly IReadOnlyDictionary<string, TaskCompletionSource<string>> _releases;

        public HeldSearches(IEnumerable<string> titles)
        {
            _releases = titles.ToDictionary(
                title => title,
                _ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously)
            );
        }

        public Task<string> HoldAsync(string title)
        {
            _started.Release();
            return _releases[title].Task.WaitAsync(Timeout);
        }

        public async Task WaitForStartsAsync(int count)
        {
            for (int started = 0; started < count; ++started)
            {
                if (!await StartsAnotherAsync(Timeout))
                {
                    throw new TimeoutException($"Only {started} of {count} searches started.");
                }
            }
        }

        public Task<bool> StartsAnotherAsync(TimeSpan timeout)
        {
            return _started.WaitAsync(timeout);
        }

        public void Release(string title, string? result = null)
        {
            _releases[title].TrySetResult(result ?? title);
        }

        public void ReleaseAll()
        {
            foreach (string title in _releases.Keys)
            {
                Release(title);
            }
        }

        public void Fail(string title, Exception failure)
        {
            _releases[title].TrySetException(failure);
        }
    }
}
