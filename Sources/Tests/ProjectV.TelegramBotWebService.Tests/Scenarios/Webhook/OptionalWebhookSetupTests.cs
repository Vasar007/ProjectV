using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.CommonWebApi.Service.Setup;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Webhook
{
    public sealed class OptionalWebhookSetupTests : ScenarioBaseTest
    {
        public OptionalWebhookSetupTests()
            : base(TelegramScenario.DefaultWebhook with { IgnoreServiceSetupErrors = true })
        {
        }

        [Fact]
        public async Task PreRunAsync_TelegramRejectsOptionalWebhook_AllowsStartup()
        {
            // Arrange.
            const string method = "setWebhook";
            TelegramApi.Failures[method] = 1;
            var serviceSetup = Factory.Services.GetRequiredService<IServiceSetup>();

            // Act.
            var onRunFailAction = await serviceSetup.PreRunAsync();
            onRunFailAction.Cancel();

            // Assert.
            TelegramApi.Calls.Should().Equal(method);
            TelegramApi.Failures[method].Should().Be(0);
        }
    }
}
