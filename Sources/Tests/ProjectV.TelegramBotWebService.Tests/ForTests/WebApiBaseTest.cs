using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.TelegramBotWebService.v1.Domain;
using ProjectV.Tests.Web;

namespace ProjectV.TelegramBotWebService.Tests.ForTests
{
    public abstract class WebApiBaseTest : WebApplicationTestBase<Startup>
    {
        private protected StubUpdateService UpdateService { get; } = new();

        protected WebApiBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TelegramWebApplicationFactory(TelegramBotWebServiceWorkingMode.WebhookViaServiceSetup)
            {
                ConfigureServices = services =>
                {
                    services.RemoveAll<IUpdateService>();
                    services.AddSingleton<IUpdateService>(UpdateService);
                }
            };
        }

        #region Helper Methods

        protected static JsonContent CreateMessageContent(long chatId, string text)
        {
            return JsonContent.Create(new TelegramMessage(chatId, text).ToUpdate(updateId: 37));
        }

        #endregion
    }
}
