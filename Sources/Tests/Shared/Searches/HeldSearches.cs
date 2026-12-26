using System;
using System.Collections.Concurrent;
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
        private readonly ConcurrentQueue<string> _startedTitles = new();

        public bool ReturnMatches { get; init; } = true;
        public string[] StartedTitles => _startedTitles.ToArray();

        public HeldSearches(IEnumerable<string> titles)
        {
            _releases = titles.ToDictionary(
                title => title,
                _ => new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously)
            );
        }

        public Task<string> HoldAsync(string title)
        {
            _startedTitles.Enqueue(title);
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

        public async Task<string[]> StartsBeforeReleaseAsync(string held, int expected)
        {
            try
            {
                await WaitForStartsAsync(expected);
                // Give an unbounded crawler time to start more titles while one reply is pending.
                await Task.Delay(TimeSpan.FromMilliseconds(250));
                return StartedTitles;
            }
            finally
            {
                Release(held);
            }
        }

        public void ReleaseAll(string? except = null)
        {
            foreach (string title in _releases.Keys)
            {
                if (title != except) Release(title);
            }
        }

        public void Fail(string title, Exception failure)
        {
            _releases[title].TrySetException(failure);
        }
    }
}
