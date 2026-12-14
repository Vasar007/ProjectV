using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProjectV.Core.Services.Clients;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios
{
    [Trait("Category", "Integration")]
    public sealed class TelegramWebhookTests
    {
        private const string UpdatePath = "/api/v1/Update";

        public TelegramWebhookTests()
        {
        }

        [Fact]
        public async Task Post_StartCommand_SendsOneGreetingToTheOriginalChat()
        {
            // Arrange.
            const long chatId = 87412;
            using var api = new StubTelegramApi();
            await using var factory = CreateFactory(api);
            using var client = factory.CreateClient();
            using var content = CreateStartCommand(chatId);

            // Act.
            using var response = await client.PostAsync(UpdatePath, content);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            JsonElement reply = api.Replies.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            api.Calls.Should().Equal("sendMessage");
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            reply.GetProperty("text").GetString().Should().StartWith("Hello!");
        }

        [Fact]
        public async Task Post_MalformedJson_RejectsTheRequestWithoutCallingTelegram()
        {
            // Arrange.
            using var api = new StubTelegramApi();
            await using var factory = CreateFactory(api);
            using var client = factory.CreateClient();
            using var content = new StringContent("{", Encoding.UTF8, "application/json");

            // Act.
            using var response = await client.PostAsync(UpdatePath, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            api.Calls.Should().BeEmpty();
        }

        #region Helper Methods

        private static TestWebApplicationFactory<Startup> CreateFactory(StubTelegramApi api)
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings =
                {
                    ["TelegramBotWebServiceOptions:WorkingMode"] =
                        nameof(TelegramBotWebServiceWorkingMode.WebhookViaServiceSetup),
                    ["TelegramBotWebServiceOptions:Bot:Token"] = StubTelegramApi.BotToken,
                    ["TelegramBotWebServiceOptions:Bot:Webhook:UseBotTokenInUrl"] = "false",
                },
                ConfigureServices = services =>
                {
                    services.RemoveAll<IHttpClientFactory>();
                    services.AddSingleton<IHttpClientFactory>(api);
                    services.RemoveAll<ICommunicationServiceClient>();
                    services.AddSingleton<ICommunicationServiceClient, StubCommunicationServiceClient>();
                }
            };
        }

        private static JsonContent CreateStartCommand(long chatId)
        {
            return JsonContent.Create(new
            {
                update_id = 1,
                message = new
                {
                    message_id = 12,
                    chat = new { id = chatId, type = "private" },
                    text = "/start"
                }
            });
        }

        #endregion
    }
}
