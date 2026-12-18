using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using WireMock.Matchers.Request;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace ProjectV.ContractTests
{
    // HttpClient.DefaultProxy applies to the whole process.
    [CollectionDefinition(nameof(ContractServer), DisableParallelization = true)]
    public sealed class ContractCollection
    {
        public ContractCollection()
        {
        }
    }

    internal sealed class ContractServer : IDisposable
    {
        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly WireMockServer _server;
        private readonly IWebProxy _previousProxy = HttpClient.DefaultProxy;
        private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;

        public Uri Address { get; }

        // A 404 for an unmatched request can also make an adapter return null.
        public IEnumerable<int?> StatusCodes => _server.LogEntries.Select(entry => (int?) entry.ResponseMessage?.StatusCode);

        public IEnumerable<string?> Paths => _server.LogEntries.Select(entry => entry.RequestMessage?.Path);

        private ContractServer(WireMockServer server)
        {
            _server = server;
            Address = new Uri(server.Url!);

            // Both the adapters and the SDKs parse English dates and numbers in the fixtures.
            var proxy = new WebProxy(Address);
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            HttpClient.DefaultProxy = proxy;
        }

        public static ContractServer Start(IRequestMatcher request, string fixture)
        {
            return StartWithJson(request, ReadFixture(fixture));
        }

        public static ContractServer StartWithJson(IRequestMatcher request, string body)
        {
            // A numeric loopback address keeps the temporary port off external interfaces.
            var server = WireMockServer.Start("http://127.0.0.1:0");
            try
            {
                AddResponse(server, request, body);
                return new ContractServer(server);
            }
            catch
            {
                server.Dispose();
                throw;
            }
        }

        public void AddResponse(IRequestMatcher request, string fixture)
        {
            AddResponse(_server, request, ReadFixture(fixture));
        }

        public int CountRequests(IRequestMatcher request)
        {
            return _server.FindLogEntries(request).Count();
        }

        internal static string ReadFixture(string fixture)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture);
            return File.ReadAllText(path);
        }

        private static void AddResponse(WireMockServer server, IRequestMatcher request, string body)
        {
            server.Given(request).RespondWith(
                Response.Create()
                    .WithStatusCode(200)
                    .WithHeader("Content-Type", "application/json; charset=utf-8")
                    .WithBody(body)
            );
        }

        public void Dispose()
        {
            HttpClient.DefaultProxy = _previousProxy;
            CultureInfo.CurrentCulture = _previousCulture;
            _server.Dispose();
        }
    }
}
