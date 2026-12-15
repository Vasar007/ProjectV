using System.Collections;
using System.Collections.Generic;
using System.Net;

namespace ProjectV.CommunicationWebService.Tests.TestCases
{
    internal sealed class TransientStatusCases : IEnumerable<object?[]>
    {
        public TransientStatusCases()
        {
        }

        public IEnumerator<object?[]> GetEnumerator()
        {
            yield return [HttpStatusCode.RequestTimeout];
            yield return [HttpStatusCode.ServiceUnavailable];
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
