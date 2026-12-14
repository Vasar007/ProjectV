using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Tests.ForTests;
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
            using var content = JsonContent.Create(new
            {
                update_id = 37,
                message = new { message_id = 12, chat = new { id = chatId, type = "private" }, text }
            });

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
