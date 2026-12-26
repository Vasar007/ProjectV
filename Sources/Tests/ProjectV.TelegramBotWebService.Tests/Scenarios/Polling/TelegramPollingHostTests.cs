using System;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Tests.ForTests;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    public sealed class TelegramPollingHostTests : ScenarioBaseTest
    {
        private const long ChatId = 78321;

        public TelegramPollingHostTests()
            : base(TelegramScenario.Polling(ChatId, "/start"))
        {
        }

        [Fact]
        public async Task Get_PollingMode_ReturnsTheDescription()
        {
            // Act.
            using var response = await Client.GetAsync(TelegramWebApplicationFactory.UpdatePath);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var description = await response.Content.ReadAsStringAsync();
            description.Should().Contain("Interaction API for TelegramBot");
        }

        [Fact]
        public async Task Start_PollingMode_SendsOneGreetingToTheOriginalChat()
        {
            // Arrange.
            var api = TelegramApi;

            // Act.
            await api.NextPoll.WaitAsync(TimeSpan.FromSeconds(15));

            // Assert.
            JsonElement reply = api.Replies.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            reply.GetProperty("chat_id").GetInt64().Should().Be(ChatId);
            reply.GetProperty("text").GetString().Should().StartWith("Hello!");
        }

        [Fact]
        public async Task Post_PollingMode_RejectsTheUpdateWithoutAReply()
        {
            // Arrange.
            const long otherChatId = 90417;
            var api = TelegramApi;
            await api.NextPoll.WaitAsync(TimeSpan.FromSeconds(15));
            using var content = JsonContent.Create(new TelegramMessage(otherChatId, "/start").ToUpdate(updateId: 2));

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            using var scope = new AssertionScope();
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            api.Replies.Should().NotContain(reply => reply.GetProperty("chat_id").GetInt64() == otherChatId);
        }
    }
}
