using System.Collections;
using System.Collections.Generic;

namespace ProjectV.Tests.Cases
{
    internal abstract class TestCaseSource<TCase> : IEnumerable<object[]>
        where TCase : notnull
    {
        protected TestCaseSource()
        {
        }

        protected abstract IEnumerable<TCase> GetCases();

        public IEnumerator<object[]> GetEnumerator()
        {
            foreach (var testCase in GetCases())
            {
                yield return [new TestCase<TCase>(testCase)];
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
