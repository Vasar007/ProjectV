using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.SteamService.Tests.TestCases
{
    public sealed record InvalidStoreReply(string Name, string Body)
    {
        public override string ToString()
        {
            return Name;
        }
    }

    internal sealed class InvalidStoreReplyCases : TestCaseSource<InvalidStoreReply>
    {
        public InvalidStoreReplyCases()
        {
        }

        protected override IEnumerable<InvalidStoreReply> GetCases()
        {
            const string data = "{\"730\":{\"success\":true,\"data\":{";
            yield return new InvalidStoreReply("HTML", "<html>Unavailable</html>");
            yield return new InvalidStoreReply("Empty body", string.Empty);
            yield return new InvalidStoreReply("Null instead of details", "null");
            yield return new InvalidStoreReply("Array instead of details", "[]");
            yield return new InvalidStoreReply("Cut before the age", data + "\"required_age\":");
            yield return new InvalidStoreReply("Cut inside a quoted age", data + "\"required_age\":\"17");
            yield return new InvalidStoreReply("Cut after a digit", data + "\"required_age\":1");
            yield return new InvalidStoreReply("Cut after the age", data + "\"required_age\":16,");
            yield return new InvalidStoreReply("Cut inside the price", data + "\"price_overview\":{");
            yield return new InvalidStoreReply("Cut after the price", data + "\"price_overview\":{\"final\":1},");
            yield return new InvalidStoreReply("Invalid age token", data + "\"required_age\":!}}}");
            yield return new InvalidStoreReply("Invalid name token", data + "\"name\":!}}}");
        }
    }
}
