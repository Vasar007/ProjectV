using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.CommonWebApi.Service.Setup;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Webhook
{
    public sealed class TelegramWebhookSetupTests : ScenarioBaseTest
    {
        public TelegramWebhookSetupTests()
            : base(TelegramScenario.DefaultWebhook)
        {
        }

        #region PreRunAsync Tests

        [Fact]
        public async Task PreRunAsync_TelegramRejectsTheWebhook_StopsTheStart()
        {
            // Arrange.
            const string method = "setWebhook";
            TelegramApi.Failures[method] = 1;
            var serviceSetup = Factory.Services.GetRequiredService<IServiceSetup>();
            Func<Task> act = () => serviceSetup.PreRunAsync();

            // Act & Assert.
            await act.Should().ThrowAsync<AggregateException>();
            TelegramApi.Calls.Should().Equal(method);
        }

        [Fact]
        public async Task PreRunAsync_TelegramAcceptsTheWebhook_RegistersTheUpdatePath()
        {
            // Arrange.
            var expectedAddress = new Uri("https://localhost/api/v1/update");
            var serviceSetup = Factory.Services.GetRequiredService<IServiceSetup>();

            // Act.
            var onRunFailAction = await serviceSetup.PreRunAsync();
            onRunFailAction.Cancel();

            // Assert.
            using var scope = new AssertionScope();
            TelegramApi.WebhookAddress.Should().Be(expectedAddress);
            TelegramApi.Calls.Should().Equal("setWebhook");
        }

        #endregion

        #region PostRunAsync Tests

        [Fact]
        public async Task PostRunAsync_TelegramFails_CompletesTheStop()
        {
            // Arrange.
            const string method = "getWebhookInfo";
            TelegramApi.Failures[method] = 1;
            var serviceSetup = Factory.Services.GetRequiredService<IServiceSetup>();
            Func<Task> act = () => serviceSetup.PostRunAsync();

            // Act & Assert.
            await act.Should().NotThrowAsync();
            TelegramApi.Calls.Should().Equal(method);
        }

        #endregion
    }
}
