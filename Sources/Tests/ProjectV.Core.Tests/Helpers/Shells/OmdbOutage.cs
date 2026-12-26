using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.Appraisers;
using ProjectV.Appraisers.Appraisals.Movie.Omdb;
using ProjectV.Core.Tests.Helpers.Communication;
using ProjectV.Core.Tests.Helpers.Generators.Shells;
using ProjectV.Core.Tests.Helpers.Stubs.Communication;
using ProjectV.Core.Tests.Helpers.Stubs.Outputters;
using ProjectV.Crawlers.Movie.Omdb;
using ProjectV.IO.Input.WebService;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;

namespace ProjectV.Core.Tests.Helpers.Shells
{
    internal sealed class OmdbOutage
    {
        public int Connections { get; private set; }
        public StubOutputter Output { get; } = new(accept: true);

        public async Task<ServiceStatus> RunAsync(string title, TimeSpan timeout)
        {
            using var messages = new MessageHandlerScope(new StubMessageHandler());
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using var stop = new CancellationTokenSource(timeout);
            Task drop = DropConnectionsAsync(listener, stop.Token);
            var previous = HttpClient.DefaultProxy;
            try
            {
                HttpClient.DefaultProxy = new WebProxy("127.0.0.1", ((IPEndPoint) listener.LocalEndpoint).Port);
                using var shell = ShellDataGenerator.Instance.CreateShell();
                shell.InputManager.Add(new InputTransmitter([title]));
                shell.CrawlersManager.Add(new OmdbCrawler("test-key"));
                shell.AppraisersManager.Add(new Appraiser<OmdbMovieInfo>(new OmdbCommonAppraisal()));
                shell.OutputManager.Add(Output);
                return await shell.Run("input").WaitAsync(timeout);
            }
            finally
            {
                HttpClient.DefaultProxy = previous;
                await stop.CancelAsync();
                await drop;
            }
        }

        private async Task DropConnectionsAsync(TcpListener listener, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    using var connection = await listener.AcceptTcpClientAsync(token);
                    ++Connections;
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // The job has ended. The listener can stop waiting for another connection.
            }
        }
    }
}
