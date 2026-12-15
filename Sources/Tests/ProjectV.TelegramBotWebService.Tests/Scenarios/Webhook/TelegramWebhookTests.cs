using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Webhook
{
    public sealed class TelegramWebhookTests : ScenarioBaseTest
    {
        public TelegramWebhookTests()
            : base(TelegramScenario.DefaultWebhook)
        {
        }

        #region Post Tests

        [Fact]
        public async Task Post_StartCommand_SendsOneGreetingToTheOriginalChat()
        {
            // Arrange.
            const long chatId = 87412;
            using var content = CreateMessageContent(chatId, "/start");

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            JsonElement reply = TelegramApi.Replies.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            TelegramApi.Calls.Should().Equal("sendMessage");
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            reply.GetProperty("text").GetString().Should().StartWith("Hello!");
        }

        [Fact]
        public async Task Post_TokenPathWithDefaultRouting_DoesNotSendAReply()
        {
            // Arrange.
            using var content = CreateMessageContent(34567, "/start");

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.TokenPath, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            TelegramApi.Calls.Should().BeEmpty();
            Logs.ContainsBotToken.Should().BeFalse();
        }

        [Fact]
        public async Task Post_MalformedJson_RejectsTheRequestWithoutCallingTelegram()
        {
            // Arrange.
            using var content = CreateMalformedJson();

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            TelegramApi.Calls.Should().BeEmpty();
        }

        #endregion
    }
}
