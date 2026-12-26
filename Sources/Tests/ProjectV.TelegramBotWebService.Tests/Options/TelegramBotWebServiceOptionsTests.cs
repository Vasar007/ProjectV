using System;
using System.Collections.Generic;
using System.IO;
using AwesomeAssertions;
using Microsoft.Extensions.Configuration;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Options
{
    public sealed class TelegramBotWebServiceOptionsTests
    {
        private const string WebhookUrlSetting = "Bot:Webhook:Url";

        public TelegramBotWebServiceOptionsTests()
        {
        }

        #region Validate Tests

        [Theory]
        [InlineData(TelegramBotWebServiceWorkingMode.Default)]
        [InlineData(TelegramBotWebServiceWorkingMode.WebhookViaServiceSetup)]
        [InlineData(TelegramBotWebServiceWorkingMode.WebhookViaHostedService)]
        [InlineData(TelegramBotWebServiceWorkingMode.PollingViaHostedService)]
        public void Validate_ShippedSettings_AcceptsEveryWorkingMode(TelegramBotWebServiceWorkingMode workingMode)
        {
            // Arrange.
            var options = CreateOptions(workingMode);
            var act = () => options.Validate();

            // Act & Assert.
            act.Should().NotThrow();
        }

        [Theory]
        [InlineData("Bot:Token", "")]
        [InlineData("Bot:NewLineSeparator", "")]
        [InlineData("Bot:Commands:Prefix", "")]
        [InlineData("Bot:Commands:Start", " ")]
        [InlineData("Bot:Polling:ProcessingMode", "42")]
        public void Validate_InvalidBotSetting_Throws(string setting, string value)
        {
            // Arrange.
            var options = CreateOptions(TelegramBotWebServiceWorkingMode.PollingViaHostedService, setting, value);
            var act = () => options.Validate();

            // Act & Assert.
            act.Should().Throw<ArgumentException>();
        }

        [Theory]
        [InlineData(TelegramBotWebServiceWorkingMode.WebhookViaServiceSetup)]
        [InlineData(TelegramBotWebServiceWorkingMode.WebhookViaHostedService)]
        public void Validate_WebhookModeWithoutAddress_Throws(TelegramBotWebServiceWorkingMode workingMode)
        {
            // Arrange.
            var options = CreateOptions(workingMode, WebhookUrlSetting, string.Empty);
            var act = () => options.Validate();

            // Act & Assert.
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void Validate_PollingModeWithoutWebhookAddress_DoesNotThrow()
        {
            // Arrange.
            var options = CreateOptions(
                TelegramBotWebServiceWorkingMode.PollingViaHostedService,
                WebhookUrlSetting,
                string.Empty
            );
            var act = () => options.Validate();

            // Act & Assert.
            act.Should().NotThrow();
        }

        #endregion

        #region Helper Methods

        private static TelegramBotWebServiceOptions CreateOptions(
            TelegramBotWebServiceWorkingMode workingMode,
            string? changedSetting = null,
            string? changedValue = null)
        {
            const string section = nameof(TelegramBotWebServiceOptions);
            var settings = new Dictionary<string, string?>
            {
                [$"{section}:WorkingMode"] = workingMode.ToString(),
                [$"{section}:Bot:Token"] = StubTelegramApi.BotToken,
            };
            if (changedSetting is not null)
            {
                settings[$"{section}:{changedSetting}"] = changedValue;
            }

            return new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
                .AddInMemoryCollection(settings)
                .Build()
                .GetSection(section)
                .Get<TelegramBotWebServiceOptions>()!;
        }

        #endregion
    }
}
