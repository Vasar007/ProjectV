using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Webhook
{
    public sealed class TelegramTokenWebhookTests : ScenarioBaseTest
    {
        public TelegramTokenWebhookTests()
            : base(TelegramBotWebServiceWorkingMode.WebhookViaHostedService, [])
        {
            UseBotTokenInUrl = true;
            ServiceApiUrl = TelegramWebApplicationFactory.CustomUpdatePath;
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
            using var content = JsonContent.Create(CreateStartCommand(chatId));
            var path = TelegramApi.WebhookAddress!.AbsolutePath;

            // Act.
            using var response = await Client.PostAsync(path, content);

            // Assert.
            string.Equals(path, TelegramWebApplicationFactory.TokenPath, StringComparison.Ordinal).Should().BeTrue();
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var reply = TelegramApi.Replies.Should().ContainSingle().Which;
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            Logs.ContainsBotToken.Should().BeFalse();
        }

        [Fact]
        public async Task Post_DefaultPath_DoesNotSendAReply()
        {
            // Arrange.
            using var content = JsonContent.Create(CreateStartCommand(26534));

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
            using var content = JsonContent.Create(CreateStartCommand(46323));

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
