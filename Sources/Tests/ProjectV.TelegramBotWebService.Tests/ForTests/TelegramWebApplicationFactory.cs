using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.Tests.Web;

namespace ProjectV.TelegramBotWebService.Tests.ForTests
{
    internal sealed class TelegramWebApplicationFactory : TestWebApplicationFactory<Startup>
    {
        public const string UpdatePath = "/api/v1/Update";

        public TelegramWebApplicationFactory()
        {
            Settings["TelegramBotWebServiceOptions:WorkingMode"] =
                nameof(TelegramBotWebServiceWorkingMode.WebhookViaServiceSetup);
            Settings["TelegramBotWebServiceOptions:Bot:Token"] = StubTelegramApi.BotToken;
            Settings["TelegramBotWebServiceOptions:Bot:Webhook:UseBotTokenInUrl"] = "false";
        }
    }
}
