using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ProjectV.Core.Services.Clients;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.Tests.Web;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure
{
    public abstract class ScenarioBaseTest : WebApplicationTestBase<Startup>
    {
        private readonly TelegramScenario _scenario;

        private protected StubTelegramLogProvider Logs { get; } = new();

        private protected StubTelegramApi TelegramApi =>
            (StubTelegramApi) Factory.Services.GetRequiredService<IHttpClientFactory>();

        private protected ScenarioBaseTest(TelegramScenario scenario)
        {
            _scenario = scenario;
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            // Keep the real update service and handlers. Only outgoing calls use stubs.
            var factory = new TelegramWebApplicationFactory(_scenario.Mode, _scenario.UseBotTokenInUrl)
            {
                ConfigureServices = services =>
                {
                    services.AddLogging(logging => logging.ClearProviders().AddProvider(Logs));
                    services.RemoveAll<IHttpClientFactory>();
                    services.AddSingleton<IHttpClientFactory>(_ => _scenario.FirstMessage is { } message
                        ? new StubTelegramApi(message.ToUpdate())
                        : new StubTelegramApi());
                    services.RemoveAll<ICommunicationServiceClient>();
                    services.AddSingleton<ICommunicationServiceClient, StubCommunicationServiceClient>();
                },
            };
            factory.Settings["Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics"] = "Information";
            factory.Settings["TelegramBotWebServiceOptions:IgnoreServiceSetupErrors"] =
                _scenario.IgnoreServiceSetupErrors.ToString();
            if (_scenario.ServiceApiUrl is not null)
            {
                factory.Settings["TelegramBotWebServiceOptions:ServiceApiUrl"] = _scenario.ServiceApiUrl;
            }

            return factory;
        }

        #region Helper Methods

        protected static JsonContent CreateMessageContent(long chatId, string text)
        {
            return JsonContent.Create(new TelegramMessage(chatId, text).ToUpdate());
        }

        #endregion
    }
}
