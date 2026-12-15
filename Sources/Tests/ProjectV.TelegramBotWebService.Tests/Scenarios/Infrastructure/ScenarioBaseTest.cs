using System.Net.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ProjectV.Core.Services.Clients;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.Tests.Web;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure
{
    public abstract class ScenarioBaseTest : WebApplicationTestBase<Startup>
    {
        private readonly TelegramBotWebServiceWorkingMode _workingMode;
        private readonly object[] _updates;

        protected bool UseBotTokenInUrl { get; init; }
        protected string? ServiceApiUrl { get; init; }

        private protected StubTelegramLogProvider Logs { get; } = new();

        private protected StubTelegramApi TelegramApi =>
            (StubTelegramApi) Factory.Services.GetRequiredService<IHttpClientFactory>();

        protected ScenarioBaseTest(TelegramBotWebServiceWorkingMode workingMode, object[] updates)
        {
            _workingMode = workingMode;
            _updates = updates;
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            // Keep the real update service and handlers. Only outgoing calls use stubs.
            var factory = new TelegramWebApplicationFactory(_workingMode, UseBotTokenInUrl)
            {
                ConfigureServices = services =>
                {
                    services.AddLogging(logging => logging.ClearProviders().AddProvider(Logs));
                    services.RemoveAll<IHttpClientFactory>();
                    services.AddSingleton<IHttpClientFactory>(_ => new StubTelegramApi(_updates));
                    services.RemoveAll<ICommunicationServiceClient>();
                    services.AddSingleton<ICommunicationServiceClient, StubCommunicationServiceClient>();
                },
            };
            factory.Settings["Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics"] = "Information";
            if (ServiceApiUrl is not null)
            {
                factory.Settings["TelegramBotWebServiceOptions:ServiceApiUrl"] = ServiceApiUrl;
            }

            return factory;
        }

        #region Helper Methods

        protected static object CreateStartCommand(long chatId)
        {
            return new
            {
                update_id = 1,
                message = new
                {
                    message_id = 12,
                    chat = new { id = chatId, type = "private" },
                    text = "/start",
                },
            };
        }

        #endregion
    }
}
