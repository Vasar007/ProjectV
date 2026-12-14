using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProjectV.Models.Data;

namespace ProjectV.Crawlers.Tests.Helpers.Stubs.Crawlers
{
    internal sealed class StubFailingCrawler : ICrawler
    {
        private readonly Exception _failure;
        private readonly bool _failDuringEnumeration;

        public string Tag => nameof(StubFailingCrawler);
        public Type TypeId => typeof(BasicInfo);

        public StubFailingCrawler(Exception failure, bool failDuringEnumeration)
        {
            _failure = failure;
            _failDuringEnumeration = failDuringEnumeration;
        }

        public IAsyncEnumerable<BasicInfo> GetResponse(string entitiyName, bool outputResults)
        {
            if (_failDuringEnumeration)
            {
                return ReadResults();
            }

            throw _failure;
        }

        public void Dispose()
        {
        }

        private async IAsyncEnumerable<BasicInfo> ReadResults()
        {
            yield return await Task.FromException<BasicInfo>(_failure);
        }
    }
}
