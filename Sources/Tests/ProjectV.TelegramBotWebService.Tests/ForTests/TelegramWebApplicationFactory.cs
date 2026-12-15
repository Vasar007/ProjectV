using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.Tests.Web;

namespace ProjectV.TelegramBotWebService.Tests.ForTests
{
    internal sealed class TelegramWebApplicationFactory : TestWebApplicationFactory<Startup>
    {
        public const string UpdatePath = "/api/v1/Update";
        public const string CustomUpdatePath = "/incoming/update";

        public const string WebhookPrefix = "incoming/updates";
        public static string TokenPath => $"/{WebhookPrefix}/{StubTelegramApi.BotToken}";

        public TelegramWebApplicationFactory(
            TelegramBotWebServiceWorkingMode workingMode,
            bool useBotTokenInUrl = false)
        {
            Settings["ProjectVServiceOptions:HttpClient:ShouldDisposeHttpClient"] = "true";
            Settings["TelegramBotWebServiceOptions:WorkingMode"] = workingMode.ToString();
            Settings["TelegramBotWebServiceOptions:Bot:Token"] = StubTelegramApi.BotToken;
            Settings["TelegramBotWebServiceOptions:Bot:Webhook:Url"] = "https://localhost/";
            Settings["TelegramBotWebServiceOptions:Bot:Webhook:BotApiUrl"] = WebhookPrefix;
            Settings["TelegramBotWebServiceOptions:Bot:Webhook:UseBotTokenInUrl"] = useBotTokenInUrl.ToString();
        }
    }
}
