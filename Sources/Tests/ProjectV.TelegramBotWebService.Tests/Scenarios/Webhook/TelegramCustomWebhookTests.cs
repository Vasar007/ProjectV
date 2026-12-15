using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Webhook
{
    public sealed class TelegramCustomWebhookTests : ScenarioBaseTest
    {
        public TelegramCustomWebhookTests()
            : base(TelegramBotWebServiceWorkingMode.WebhookViaHostedService, [])
        {
            ServiceApiUrl = TelegramWebApplicationFactory.CustomUpdatePath;
        }

        #region Post Tests

        [Fact]
        public async Task Post_RegisteredServicePath_SendsOneReplyToTheOriginalChat()
        {
            // Arrange.
            const long chatId = 45123;
            using var content = JsonContent.Create(CreateStartCommand(chatId));
            var path = TelegramApi.WebhookAddress!.AbsolutePath;

            // Act.
            using var response = await Client.PostAsync(path, content);

            // Assert.
            var registeredAsConfigured = string.Equals(
                path,
                TelegramWebApplicationFactory.CustomUpdatePath,
                StringComparison.Ordinal
            );
            registeredAsConfigured.Should().BeTrue();
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var reply = TelegramApi.Replies.Should().ContainSingle().Which;
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
        }

        [Fact]
        public async Task Post_DefaultPath_DoesNotSendAReply()
        {
            // Arrange.
            using var content = JsonContent.Create(CreateStartCommand(91462));

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            TelegramApi.Calls.Should().Equal("setWebhook");
        }

        #endregion
    }
}
