using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Core.DependencyInjection;
using ProjectV.Core.Tests.Helpers.Http;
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
            var services = HttpRetryFixture.CreateServices();
            var options = HttpRetryFixture.CreateOptions(retries: 0, TimeSpan.Zero);
            var cases = new List<NullArgumentCase>
            {
                new(() => ServiceCollectionExtensions.AddHttpClientWithOptions(null!, options), "services"),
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
            using var fixture = HttpRetryFixture.WithFailures(
                sample.Retries,
                TimeSpan.Zero,
                sample.Failures,
                failure: HttpStatusCode.ServiceUnavailable,
                then: HttpStatusCode.OK
            );

            // Act.
            using var response = await fixture.Client.GetAsync(ProbeUrl);

            // Assert.
            using var scope = new AssertionScope();
            fixture.RegisteredName.Should().Be(HttpRetryFixture.ClientName);
            response.StatusCode.Should().Be(sample.ExpectedStatus);
            fixture.Attempts.Should().Be(sample.ExpectedAttempts);
        }

        [Theory]
        [InlineData(HttpStatusCode.OK)]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.Unauthorized)]
        public async Task AddHttpClientWithOptions_DoesNotRetryNonTransientResponses(HttpStatusCode status)
        {
            // Arrange.
            using var fixture = HttpRetryFixture.WithResponse(retries: 3, TimeSpan.Zero, status);

            // Act.
            using var response = await fixture.Client.GetAsync(ProbeUrl);

            // Assert.
            using var scope = new AssertionScope();
            fixture.RegisteredName.Should().Be(HttpRetryFixture.ClientName);
            response.StatusCode.Should().Be(status);
            fixture.Attempts.Should().Be(1);
        }

        [Fact]
        public async Task AddHttpClientWithOptions_RetriesAReadAfterTimeout()
        {
            // Arrange.
            using var fixture = HttpRetryFixture.WithTimeout(retries: 1, TimeSpan.Zero, then: HttpStatusCode.OK);

            // Act.
            using var response = await fixture.Client.GetAsync(ProbeUrl);

            // Assert.
            fixture.RegisteredName.Should().Be(HttpRetryFixture.ClientName);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            fixture.Attempts.Should().Be(2);
        }
    }
}
