using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.ForTests;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure
{
    internal sealed record TelegramScenario(
        TelegramBotWebServiceWorkingMode Mode,
        string? ServiceApiUrl = null,
        bool UseBotTokenInUrl = false,
        bool IgnoreServiceSetupErrors = false,
        TelegramMessage? FirstMessage = null)
    {
        public static TelegramScenario DefaultWebhook { get; } =
            new(TelegramBotWebServiceWorkingMode.WebhookViaServiceSetup);

        public static TelegramScenario CustomWebhook { get; } = new(
            TelegramBotWebServiceWorkingMode.WebhookViaHostedService,
            TelegramWebApplicationFactory.CustomUpdatePath
        );

        public static TelegramScenario TokenWebhook { get; } = CustomWebhook with { UseBotTokenInUrl = true };

        public static TelegramScenario Polling(long chatId, string text)
        {
            return new TelegramScenario(
                TelegramBotWebServiceWorkingMode.PollingViaHostedService,
                FirstMessage: new TelegramMessage(chatId, text)
            );
        }
    }
}
