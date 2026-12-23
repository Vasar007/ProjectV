using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ProjectV.Crawlers;
using ProjectV.Models.Data;

namespace ProjectV.Tests.Searches
{
    internal static class SimultaneousSearch
    {
        private const int WorkerCount = 8;

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        public static IReadOnlyList<string> CreateTitles(int count)
        {
            return Enumerable.Range(1, count).Select(number => $"Title {number:D5}").ToList();
        }

        // The workers use the same order, so they ask for each title at almost the same time.
        public static async Task<IReadOnlyList<string>> FindTitlesAsync(ICrawler crawler, IReadOnlyList<string> titles)
        {
            var workers = Enumerable.Range(0, WorkerCount).Select(_ => Task.Run(() => SearchAsync(crawler, titles)));
            var results = await Task.WhenAll(workers).WaitAsync(Timeout);
            return results.SelectMany(found => found).Order(StringComparer.Ordinal).ToList();
        }

        private static async Task<List<string>> SearchAsync(ICrawler crawler, IReadOnlyList<string> titles)
        {
            var found = new List<string>();
            foreach (string title in titles)
            {
                await foreach (BasicInfo thing in crawler.GetResponse(title, outputResults: false))
                {
                    found.Add(thing.Title);
                }
            }

            return found;
        }
    }
}
