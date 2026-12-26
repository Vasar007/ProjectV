using System;
using System.Globalization;
using System.Net;
using ProjectV.ContractTests;
using WireMock.Matchers.Request;
using WireMock.RequestBuilders;

namespace ProjectV.TmdbService.Tests.Helpers
{
    internal sealed class TmdbFixture : IDisposable
    {
        internal const string ApiKey = "test-key";

        public ContractServer Server { get; }
        public TmdbClient Client { get; }

        private TmdbFixture(ContractServer server)
        {
            Server = server;
            try
            {
                Client = CreateClient(server);
            }
            catch
            {
                server.Dispose();
                throw;
            }
        }

        public static TmdbFixture ForSearch(string title, string fixture, int? page = null, int? year = null)
        {
            return new TmdbFixture(ContractServer.Start(Search(title, page, year), fixture));
        }

        public static TmdbFixture WithUnavailableSearch(string title)
        {
            var server = ContractServer.StartWithJson(Search(title), "{}", HttpStatusCode.ServiceUnavailable);
            var fixture = new TmdbFixture(server);
            fixture.Client.MaxRetryCount = 0;
            return fixture;
        }

        public static TmdbFixture ForConfiguration()
        {
            return new TmdbFixture(StartConfigurationServer());
        }

        internal static ContractServer StartConfigurationServer()
        {
            return ContractServer.Start(Configuration(), "configuration-success.json");
        }

        internal static IRequestMatcher Configuration()
        {
            return Request.Create().UsingGet().WithPath("/3/configuration");
        }

        internal static IRequestMatcher Search(string title, int? page = null, int? year = null)
        {
            var request = Request.Create().UsingGet().WithPath("/3/search/movie").WithParam("query", title);
            if (page.HasValue)
            {
                request.WithParam("page", page.Value.ToString(CultureInfo.InvariantCulture));
            }

            if (year.HasValue)
            {
                request.WithParam("year", year.Value.ToString(CultureInfo.InvariantCulture));
            }

            return request;
        }

        internal static TmdbClient CreateClient(ContractServer server)
        {
            return new TmdbClient(ApiKey, useSsl: false, baseUrl: server.Address.Authority);
        }

        public void Dispose()
        {
            using (Server)
            {
                Client.Dispose();
            }
        }
    }
}
