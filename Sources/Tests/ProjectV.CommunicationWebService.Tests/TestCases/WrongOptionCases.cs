using System.Collections;
using System.Collections.Generic;

namespace ProjectV.CommunicationWebService.Tests.TestCases
{
    internal sealed class WrongOptionCases : IEnumerable<object[]>
    {
        public WrongOptionCases()
        {
        }

        public IEnumerator<object[]> GetEnumerator()
        {
            yield return ["ProjectVServiceOptions:RestApi", "ConfigurationServiceBaseAddress", ""];
            yield return ["ProjectVServiceOptions:RestApi", "ProcessingServiceBaseAddress", "processing-host"];
            yield return ["ProjectVServiceOptions:RestApi", "ProcessingServiceBaseAddress", "/processing"];
            yield return ["ProjectVServiceOptions:RestApi", "ConfigurationServiceApiUrl", ""];
            yield return ["ProjectVServiceOptions:RestApi", "ProcessingServiceApiUrl", " "];
            yield return ["UserServiceOptions", "SystemUserName", ""];
            yield return ["UserServiceOptions", "SystemUserPassword", ""];
            yield return ["JwtOptions", "SecretKey", "not base64"];
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
