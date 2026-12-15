using System.Collections;
using System.Collections.Generic;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Http;

namespace ProjectV.CommunicationWebService.Tests.TestCases
{
    internal sealed class UnusableTokenCases : IEnumerable<object?[]>
    {
        public UnusableTokenCases()
        {
        }

        public IEnumerator<object?[]> GetEnumerator()
        {
            yield return [null];
            yield return [" "];
            yield return [StubJobHandler.FirstToken];
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
