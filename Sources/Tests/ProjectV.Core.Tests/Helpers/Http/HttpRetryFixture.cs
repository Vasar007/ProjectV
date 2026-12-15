using System;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.Configuration.Options;
using ProjectV.Core.DependencyInjection;
using ProjectV.Core.Tests.Helpers.Stubs.Http;

namespace ProjectV.Core.Tests.Helpers.Http
{
    internal sealed class HttpRetryFixture : IDisposable
    {
        public const string ClientName = "retry-client";

        private readonly ServiceProvider _provider;
        private readonly StubHttpMessageHandler _handler;

        public HttpClient Client { get; }
        public string RegisteredName { get; }
        public int Attempts => _handler.Attempts;

        private HttpRetryFixture(int retries, TimeSpan interval, Func<int, HttpStatusCode> respond)
        {
            var options = CreateOptions(retries, interval);
            var services = CreateServices();
            var builder = services.AddHttpClientWithOptions(options);
            RegisteredName = builder.Name;
            _handler = new StubHttpMessageHandler(attempt => new HttpResponseMessage(respond(attempt)));
            try
            {
                builder.ConfigurePrimaryHttpMessageHandler(() => _handler);
                _provider = services.BuildServiceProvider();
                var factory = _provider.GetRequiredService<IHttpClientFactory>();
                Client = factory.CreateClient(RegisteredName);
            }
            catch
            {
                _provider?.Dispose();
                _handler.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            Client.Dispose();
            _provider.Dispose();
            _handler.Dispose();
        }

        public static IServiceCollection CreateServices()
        {
            return new ServiceCollection();
        }

        public static HttpClientOptions CreateOptions(int retries, TimeSpan interval)
        {
            return new HttpClientOptions
            {
                HttpClientDefaultName = ClientName,
                RetryCountOnFailed = retries,
                RetryTimeoutOnFailed = interval,
            };
        }

        public static HttpRetryFixture WithFailures(
            int retries,
            TimeSpan interval,
            int failures,
            HttpStatusCode failure,
            HttpStatusCode then
        )
        {
            return new HttpRetryFixture(retries, interval, attempt => attempt <= failures ? failure : then);
        }

        public static HttpRetryFixture WithResponse(int retries, TimeSpan interval, HttpStatusCode status)
        {
            return new HttpRetryFixture(retries, interval, _ => status);
        }

        public static HttpRetryFixture WithTimeout(int retries, TimeSpan interval, HttpStatusCode then)
        {
            return new HttpRetryFixture(
                retries,
                interval,
                attempt => attempt == 1 ? throw new TimeoutException() : then
            );
        }
    }
}
