using System;
using System.Collections.Concurrent;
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
        private readonly RecordingProxy _proxy;
        private readonly IWebProxy _previousProxy = HttpClient.DefaultProxy;
        private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;

        public Uri Address { get; }

        // A 404 for an unmatched request can also make an adapter return null.
        public IEnumerable<int?> StatusCodes => _server.LogEntries.Select(entry => (int?) entry.ResponseMessage?.StatusCode);

        public IEnumerable<string?> Paths => _server.LogEntries.Select(entry => entry.RequestMessage?.Path);

        // An HTTPS request asks the proxy for a tunnel, so the server log cannot show its address.
        public IEnumerable<Uri> Destinations => _proxy.Destinations;

        private ContractServer(WireMockServer server)
        {
            _server = server;
            Address = new Uri(server.Url!);

            // Both the adapters and the SDKs parse English dates and numbers in the fixtures.
            _proxy = new RecordingProxy(Address);
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            HttpClient.DefaultProxy = _proxy;
        }

        public static ContractServer Start(IRequestMatcher request, string fixture)
        {
            return StartWithJson(request, ReadFixture(fixture));
        }

        public static ContractServer StartWithJson(
            IRequestMatcher request,
            string body,
            HttpStatusCode status = HttpStatusCode.OK
        )
        {
            // A numeric loopback address keeps the temporary port off external interfaces.
            var server = WireMockServer.Start("http://127.0.0.1:0");
            try
            {
                AddResponse(server, request, body, status);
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
            AddResponse(_server, request, ReadFixture(fixture), HttpStatusCode.OK);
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

        private static void AddResponse(
            WireMockServer server,
            IRequestMatcher request,
            string body,
            HttpStatusCode status
        )
        {
            server.Given(request).RespondWith(
                Response.Create()
                    .WithStatusCode((int) status)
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

        private sealed class RecordingProxy : IWebProxy
        {
            private readonly Uri _address;

            public ConcurrentQueue<Uri> Destinations { get; } = new();
            public ICredentials? Credentials { get; set; }

            public RecordingProxy(Uri address)
            {
                _address = address;
            }

            public Uri GetProxy(Uri destination)
            {
                Destinations.Enqueue(destination);
                return _address;
            }

            public bool IsBypassed(Uri host)
            {
                return false;
            }
        }
    }
}
