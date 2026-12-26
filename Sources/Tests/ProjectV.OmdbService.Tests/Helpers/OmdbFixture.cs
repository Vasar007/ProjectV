using System;
using System.Globalization;
using System.Net;
using ProjectV.ContractTests;
using WireMock.Matchers.Request;
using WireMock.RequestBuilders;

namespace ProjectV.OmdbService.Tests.Helpers
{
    internal sealed class OmdbFixture : IDisposable
    {
        public const string ApiKey = "test-key";

        public ContractServer Server { get; }
        public OmdbClient Client { get; }

        public OmdbFixture(string title, string fixture, string culture = "")
            : this(ContractServer.Start(MovieRequest(title), fixture), culture)
        {
        }

        private OmdbFixture(ContractServer server, string culture)
        {
            Server = server;
            try
            {
                // The server selects the invariant culture at startup.
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Client = new OmdbClient(ApiKey, Server.Address);
            }
            catch
            {
                Server.Dispose();
                throw;
            }
        }

        public static OmdbFixture WithResponse(string title, string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            var server = ContractServer.StartWithJson(MovieRequest(title), body, status);
            return new OmdbFixture(server, culture: "");
        }

        public static OmdbFixture WithRejectedKey(string title)
        {
            const string body = "{\"Response\":\"False\",\"Error\":\"Invalid API key!\"}";
            return WithResponse(title, body, HttpStatusCode.Unauthorized);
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
            return Request.Create()
                .UsingGet()
                .WithPath("/")
                .WithParam("t", title)
                .WithParam("apikey", ApiKey)
                .WithParam("plot", "short")
                .WithParam("tomatoes", bool.FalseString);
        }
    }
}
