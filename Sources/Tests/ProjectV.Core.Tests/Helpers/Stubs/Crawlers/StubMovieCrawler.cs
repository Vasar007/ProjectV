using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.Crawlers;
using ProjectV.Models.Data;

namespace ProjectV.Core.Tests.Helpers.Stubs.Crawlers
{
    internal sealed class StubMovieCrawler : ICrawler
    {
        private readonly Func<TmdbMovieInfo> _search;

        public string Tag => nameof(StubMovieCrawler);
        public Type TypeId => typeof(TmdbMovieInfo);
        public List<string> Queries { get; } = new();

        public StubMovieCrawler(Func<TmdbMovieInfo> search)
        {
            _search = search;
        }

        public async IAsyncEnumerable<BasicInfo> GetResponse(string entityName, bool outputResults)
        {
            await Task.Yield();
            Queries.Add(entityName);
            yield return _search();
        }

        public void Dispose()
        {
        }
    }
}
