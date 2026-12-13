using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using AwesomeAssertions;
using NLog.Config;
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
    }

    internal sealed class ContractServer : IDisposable
    {
        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly WireMockServer _server;
        private readonly IWebProxy _previousProxy = HttpClient.DefaultProxy;
        private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;

        public Uri Address { get; }

        [ModuleInitializer]
        internal static void ConfigureLogging()
        {
            // Keep the adapters from opening the application log files.
            NLog.LogManager.Configuration = new LoggingConfiguration();
        }

        private ContractServer(WireMockServer server)
        {
            _server = server;
            Address = new Uri(server.Url!);

            // Both the adapters and the SDKs parse English dates and numbers in the fixtures.
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            HttpClient.DefaultProxy = new WebProxy(Address);
        }

        public static ContractServer Start(IRequestMatcher request, string fixture)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture);
            string body = File.ReadAllText(path);
            var server = WireMockServer.Start();
            try
            {
                server.Given(request).RespondWith(
                    Response.Create()
                        .WithStatusCode(200)
                        .WithHeader("Content-Type", "application/json; charset=utf-8")
                        .WithBody(body)
                );
                return new ContractServer(server);
            }
            catch
            {
                server.Dispose();
                throw;
            }
        }

        public void AssertSingleMatch()
        {
            // A 404 for an unmatched request can also make an adapter return null.
            var entry = _server.LogEntries.Should().ContainSingle().Which;
            entry.ResponseMessage!.StatusCode.Should().Be(200);
        }

        public void Dispose()
        {
            HttpClient.DefaultProxy = _previousProxy;
            CultureInfo.CurrentCulture = _previousCulture;
            _server.Dispose();
        }
    }
}
