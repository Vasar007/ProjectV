using System;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.CommonWebApi.Service.Hosted;
using ProjectV.TelegramBotWebService.Tests.Helpers.Logging;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.TelegramBotWebService.v1.Domain;
using ProjectV.TelegramBotWebService.v1.Domain.Services.Hosted;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    // The log capture replaces the process-wide NLog configuration.
    [CollectionDefinition(nameof(PollingErrorTests), DisableParallelization = true)]
    public sealed class PollingLogCollection
    {
        public PollingLogCollection()
        {
        }
    }

    [Collection(nameof(PollingErrorTests))]
    [Trait("Category", "Integration")]
    public sealed class PollingErrorTests
    {
        public PollingErrorTests()
        {
        }

        [Fact]
        public async Task Polling_StopWhileTheStartKeepsFailing_EndsWithoutAnotherCall()
        {
            // Arrange.
            const string method = "deleteWebhook";
            // Shorter than the wait after an error, so the stop must end that wait.
            var stopLimit = TimeSpan.FromSeconds(2);
            using var log = new ApplicationErrorLog(typeof(UpdateService));
            await using var fixture = new PollingFixture([]);
            fixture.Api.Failures[method] = int.MaxValue;

            // Act.
            await fixture.Processor.StartAsync(CancellationToken.None);
            await log.FirstError.WaitAsync(fixture.Timeout);
            using var stopTimeout = new CancellationTokenSource(stopLimit);
            await fixture.Processor.StopAsync(stopTimeout.Token);

            // Assert.
            using var scope = new AssertionScope();
            fixture.Processor.ExecuteTask!.IsCompletedSuccessfully.Should().BeTrue();
            fixture.Api.Calls.Should().Equal(method);
        }

        [Fact]
        public async Task StartAsync_PollingFailsInTheBackground_LogsTheError()
        {
            // Arrange.
            var expectedError = new InvalidOperationException("Polling failed.");
            using var log = new ApplicationErrorLog(typeof(HostedServiceSafeWrapper));
            var polling = new StubFailedBotPolling();
            using var processor = new PoolingProcessor(polling);
            var service = new HostedServiceSafeWrapper(processor);

            // Act.
            await service.StartAsync(CancellationToken.None);
            polling.Fail(expectedError);
            var loggedError = await log.FirstError.WaitAsync(TimeSpan.FromSeconds(15));
            await service.StopAsync(CancellationToken.None);

            // Assert.
            loggedError.Should().BeSameAs(expectedError);
        }
    }
}
