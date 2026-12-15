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
using ProjectV.Core.Tests.TestCases;
using ProjectV.Tests;
using ProjectV.Tests.Cases;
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
        [ClassData(typeof(HttpRetryCases))]
        public async Task AddHttpClientWithOptions_StopsAtSuccessOrTheRetryLimit(TestCase<HttpRetry> testCase)
        {
            // Arrange.
            var sample = testCase.Value;
            var options = CreateOptions(sample.Retries);
            using var handler = CreateHandler(
                attempt => attempt <= sample.Failures ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK
            );
            using var provider = CreateProvider(options, handler);
            using var client = CreateClient(provider, options);

            // Act.
            using var response = await client.GetAsync(ProbeUrl);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(sample.ExpectedStatus);
            handler.Attempts.Should().Be(sample.ExpectedAttempts);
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

        [Fact]
        public async Task AddHttpClientWithOptions_RetriesAReadAfterTimeout()
        {
            // Arrange.
            var options = CreateOptions(retries: 1);
            using var handler = CreateHandler(attempt => attempt == 1 ? throw new TimeoutException() : HttpStatusCode.OK);
            using var provider = CreateProvider(options, handler);
            using var client = CreateClient(provider, options);

            // Act.
            using var response = await client.GetAsync(ProbeUrl);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            handler.Attempts.Should().Be(2);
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
