using System;
using System.Globalization;
using ProjectV.ContractTests;
using WireMock.Matchers.Request;
using WireMock.RequestBuilders;

namespace ProjectV.OmdbService.Tests.Helpers
{
    internal sealed class OmdbFixture : IDisposable
    {
        public ContractServer Server { get; }
        public OmdbClient Client { get; }

        public OmdbFixture(string title, string fixture, string culture = "")
        {
            Server = ContractServer.Start(MovieRequest(title), fixture);
            try
            {
                // The server selects the invariant culture at startup.
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Client = new OmdbClient("test-key");
            }
            catch
            {
                Server.Dispose();
                throw;
            }
        }

        public void AddMovie(string title, string fixture)
        {
            Server.AddResponse(MovieRequest(title), fixture);
        }

        public int RequestsFor(string title)
        {
            return Server.CountRequests(MovieRequest(title));
        }

        public void Dispose()
        {
            using (Server)
            {
                Client.Dispose();
            }
        }

        private static IRequestMatcher MovieRequest(string title)
        {
            return Request.Create().UsingGet().WithPath("/").WithParam("t", title);
        }
    }
}
