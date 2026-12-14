using System.Net.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProjectV.Core.Services.Clients;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.Tests.Web;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure
{
    public abstract class ScenarioBaseTest : WebApplicationTestBase<Startup>
    {
        private protected StubTelegramApi TelegramApi =>
            (StubTelegramApi) Factory.Services.GetRequiredService<IHttpClientFactory>();

        protected ScenarioBaseTest()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            // Keep the real update service and handlers. Only outgoing calls use stubs.
            return new TelegramWebApplicationFactory
            {
                ConfigureServices = services =>
                {
                    services.RemoveAll<IHttpClientFactory>();
                    services.AddSingleton<IHttpClientFactory>(_ => new StubTelegramApi());
                    services.RemoveAll<ICommunicationServiceClient>();
                    services.AddSingleton<ICommunicationServiceClient, StubCommunicationServiceClient>();
                }
            };
        }
    }
}
