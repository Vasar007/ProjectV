using System.Collections.Generic;
using System.Net;
using ProjectV.Tests.Cases;

namespace ProjectV.Core.Tests.TestCases
{
    public sealed record HttpRetry(int Retries, int Failures, HttpStatusCode ExpectedStatus, int ExpectedAttempts);

    internal sealed class HttpRetryCases : TestCaseSource<HttpRetry>
    {
        public HttpRetryCases()
        {
        }

        protected override IEnumerable<HttpRetry> GetCases()
        {
            const HttpStatusCode unavailable = HttpStatusCode.ServiceUnavailable;
            const HttpStatusCode ok = HttpStatusCode.OK;
            yield return new HttpRetry(Retries: 0, Failures: 2, ExpectedStatus: unavailable, ExpectedAttempts: 1);
            yield return new HttpRetry(Retries: 1, Failures: 2, ExpectedStatus: unavailable, ExpectedAttempts: 2);
            yield return new HttpRetry(Retries: 2, Failures: 2, ExpectedStatus: ok, ExpectedAttempts: 3);
            yield return new HttpRetry(Retries: 4, Failures: 2, ExpectedStatus: ok, ExpectedAttempts: 3);
            yield return new HttpRetry(Retries: 2, Failures: 3, ExpectedStatus: unavailable, ExpectedAttempts: 3);
            yield return new HttpRetry(Retries: 3, Failures: 3, ExpectedStatus: ok, ExpectedAttempts: 4);
        }
    }
}
