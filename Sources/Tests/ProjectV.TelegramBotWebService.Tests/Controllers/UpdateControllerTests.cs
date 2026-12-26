using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using Telegram.Bot.Types.Enums;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Controllers
{
    public sealed class UpdateControllerTests : WebApiBaseTest
    {
        public UpdateControllerTests()
        {
        }

        [Fact]
        public async Task Post_TextMessage_ForwardsTheChatAndTextOnce()
        {
            // Arrange.
            const long chatId = 8753120;
            const string text = "sample message";
            using var content = CreateMessageContent(chatId, text);

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var update = UpdateService.Updates.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            (update.Message?.Chat.Id).Should().Be(chatId);
            (update.Message?.Text).Should().Be(text);
        }

        [Fact]
        public async Task Post_CompleteUpdate_KeepsTheIdentifiersSenderAndTimestamp()
        {
            // Arrange.
            const int updateId = 904512377;
            const int messageId = 5120;
            const long chatId = 8753120;
            var expectedDate = new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc);
            using var content = JsonContent.Create(
                new TelegramMessage(chatId, "/start").ToCommandUpdate(updateId, messageId)
            );

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var update = UpdateService.Updates.Should().ContainSingle().Which;
            var message = update.Message;
            message.Should().NotBeNull();
            using var scope = new AssertionScope();
            update.Id.Should().Be(updateId);
            message!.Id.Should().Be(messageId);
            message.Date.Should().Be(expectedDate);
            (message.From?.Id).Should().Be(chatId);
            message.Entities.Should().ContainSingle().Which.Type.Should().Be(MessageEntityType.BotCommand);
        }

        [Fact]
        public async Task Post_NullUpdate_RejectsTheRequestBeforeDispatch()
        {
            // Arrange.
            using var content = JsonContent.Create<object?>(null);

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            UpdateService.Updates.Should().BeEmpty();
        }
    }
}
