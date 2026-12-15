using System;
using System.Net;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Webhook
{
    public sealed class TelegramTokenWebhookTests : ScenarioBaseTest
    {
        public TelegramTokenWebhookTests()
            : base(TelegramScenario.TokenWebhook)
        {
        }

        #region Get Tests

        [Fact]
        public async Task Get_UpdateInfo_ReturnsTheServiceDescription()
        {
            // Arrange.
            const string path = TelegramWebApplicationFactory.UpdatePath;

            // Act.
            using var response = await Client.GetAsync(path);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync()).Should().Contain("Interaction API for TelegramBot");
        }

        #endregion

        #region Post Tests

        [Fact]
        public async Task Post_RegisteredPath_SendsOneReplyToTheOriginalChat()
        {
            // Arrange.
            const long chatId = 56231;
            using var content = CreateMessageContent(chatId, "/start");
            var registered = TelegramApi.WebhookAddress!;
            var expected = $"https://localhost/incoming/updates/{StubTelegramApi.BotToken}";

            // Act.
            using var response = await Client.PostAsync(registered.AbsolutePath, content);

            // Assert.
            var matches = string.Equals(registered.AbsoluteUri, expected, StringComparison.Ordinal);
            matches.Should().BeTrue();
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var reply = TelegramApi.Replies.Should().ContainSingle().Which;
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            Logs.ContainsBotToken.Should().BeFalse();
        }

        [Fact]
        public async Task Post_DefaultPath_DoesNotSendAReply()
        {
            // Arrange.
            using var content = CreateMessageContent(26534, "/start");

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            TelegramApi.Calls.Should().Equal("setWebhook");
        }

        [Fact]
        public async Task Post_TokenWithDifferentCase_DoesNotSendAReply()
        {
            // Arrange.
            var token = StubTelegramApi.BotToken.ToUpperInvariant();
            var path = $"/{TelegramWebApplicationFactory.WebhookPrefix}/{token}";
            using var content = CreateMessageContent(46323, "/start");

            // Act.
            using var response = await Client.PostAsync(path, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            TelegramApi.Calls.Should().Equal("setWebhook");
        }

        #endregion
    }
}
