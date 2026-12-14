using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.Configuration.Options;
using ProjectV.Core.DependencyInjection;
using ProjectV.Core.Tests.Helpers.Stubs.Http;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Core.Tests.Net
{
    [Trait("Category", "Unit")]
    public sealed class HttpClientPollyPolicyTests
    {
        private const string ProbeUrl = "https://service.test/probe";

        public HttpClientPollyPolicyTests()
        {
        }

        [Fact]
        public void AddHttpClientWithOptions_RejectsEachMissingArgument()
        {
            // Arrange.
            var services = new ServiceCollection();
            var cases = new List<NullArgumentCase>
            {
                new(() => ServiceCollectionExtensions.AddHttpClientWithOptions(null!, CreateOptions(0)), "services"),
                new(() => services.AddHttpClientWithOptions(null!), "options"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Theory]
        [InlineData(0, 2, HttpStatusCode.ServiceUnavailable, 1)]
        [InlineData(1, 2, HttpStatusCode.ServiceUnavailable, 2)]
        [InlineData(2, 2, HttpStatusCode.OK, 3)]
        [InlineData(4, 2, HttpStatusCode.OK, 3)]
        [InlineData(2, 3, HttpStatusCode.ServiceUnavailable, 3)]
        [InlineData(3, 3, HttpStatusCode.OK, 4)]
        public async Task AddHttpClientWithOptions_StopsAtSuccessOrTheRetryLimit(
            int retries,
            int failuresBeforeSuccess,
            HttpStatusCode expectedStatus,
            int expectedAttempts
        )
        {
            // Arrange.
            var options = CreateOptions(retries);
            using var handler = CreateHandler(attempt =>
                attempt <= failuresBeforeSuccess ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK
            );
            using var provider = CreateProvider(options, handler);
            using var client = CreateClient(provider, options);

            // Act.
            using var response = await client.GetAsync(ProbeUrl);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(expectedStatus);
            handler.Attempts.Should().Be(expectedAttempts);
        }

        [Theory]
        [InlineData(HttpStatusCode.OK)]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.Unauthorized)]
        public async Task AddHttpClientWithOptions_DoesNotRetryNonTransientResponses(HttpStatusCode status)
        {
            // Arrange.
            var options = CreateOptions(retries: 3);
            using var handler = CreateHandler(_ => status);
            using var provider = CreateProvider(options, handler);
            using var client = CreateClient(provider, options);

            // Act.
            using var response = await client.GetAsync(ProbeUrl);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(status);
            handler.Attempts.Should().Be(1);
        }

        #region Helper Methods

        private static HttpClientOptions CreateOptions(int retries)
        {
            return new HttpClientOptions
            {
                HttpClientDefaultName = "retry-client",
                RetryCountOnFailed = retries,
                RetryTimeoutOnFailed = TimeSpan.Zero,
            };
        }

        private static StubHttpMessageHandler CreateHandler(Func<int, HttpStatusCode> status)
        {
            return new StubHttpMessageHandler(attempt => new HttpResponseMessage(status(attempt)));
        }

        private static ServiceProvider CreateProvider(HttpClientOptions options, HttpMessageHandler handler)
        {
            var services = new ServiceCollection();
            var builder = services.AddHttpClientWithOptions(options);
            builder.Name.Should().Be(options.HttpClientDefaultName);
            builder.ConfigurePrimaryHttpMessageHandler(() => handler);
            return services.BuildServiceProvider();
        }

        private static HttpClient CreateClient(ServiceProvider provider, HttpClientOptions options)
        {
            var factory = provider.GetRequiredService<IHttpClientFactory>();
            return factory.CreateClient(options.HttpClientDefaultName);
        }

        #endregion
    }
}
