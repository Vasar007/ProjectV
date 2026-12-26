using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.Models.Data;

namespace ProjectV.Tests.Searches
{
    internal sealed class OverlapCounter
    {
        private static readonly TimeSpan SearchTime = TimeSpan.FromMilliseconds(50);

        private readonly object _syncRoot = new();
        private int _openSearches;

        public int MaxOpenSearches { get; private set; }

        public OverlapCounter()
        {
        }

        public async IAsyncEnumerable<BasicInfo> SearchAsync(string title)
        {
            CountSearch(1);
            await Task.Delay(SearchTime);
            CountSearch(-1);
            yield return new BasicInfo(1, title, 12, 7.5);
        }

        private void CountSearch(int change)
        {
            lock (_syncRoot)
            {
                _openSearches += change;
                MaxOpenSearches = Math.Max(MaxOpenSearches, _openSearches);
            }
        }
    }
}
