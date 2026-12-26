using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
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
        public async Task Post_CompleteStartCommand_SendsOneGreetingToTheOriginalChat()
        {
            // Arrange.
            const long chatId = 61904;
            using var content = JsonContent.Create(
                new TelegramMessage(chatId, "/start").ToCommandUpdate(updateId: 904512378, messageId: 5121)
            );

            // Act.
            using var response = await Client.PostAsync(TelegramWebApplicationFactory.UpdatePath, content);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            JsonElement reply = TelegramApi.Replies.Should().ContainSingle().Which;
            using var scope = new AssertionScope();
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            reply.GetProperty("text").GetString().Should().StartWith("Hello!");
        }

        [Fact]
        public async Task Post_SameUpdateTwice_ContinuesTheRequestOnlyOnce()
        {
            // Arrange.
            const long chatId = 45190;
            const string service = "Tmdb";
            var start = new TelegramMessage(chatId, "/request").ToUpdate(updateId: 1);
            var choice = new TelegramMessage(chatId, service).ToUpdate(updateId: 2);

            // Act.
            using var started = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, start);
            using var chosen = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, choice);
            using var repeated = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, choice);

            // Assert.
            using var scope = new AssertionScope();
            started.StatusCode.Should().Be(HttpStatusCode.OK);
            chosen.StatusCode.Should().Be(HttpStatusCode.OK);
            repeated.StatusCode.Should().Be(HttpStatusCode.OK);
            TelegramApi.Replies.Should().HaveCount(2);
            TelegramApi.Replies[^1].GetProperty("text").GetString().Should().StartWith($"Enter data for {service}.");
        }

        [Fact]
        public async Task Post_OutOfOrderUpdatesWithALaterDuplicate_GreetsEachChatOnce()
        {
            // Arrange.
            const long firstChat = 7601;
            const long secondChat = 7602;
            var first = new TelegramMessage(firstChat, "/start").ToCommandUpdate(updateId: 20, messageId: 41);
            var second = new TelegramMessage(secondChat, "/start").ToCommandUpdate(updateId: 10, messageId: 42);

            // Act.
            using var original = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, first);
            using var other = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, second);
            using var repeated = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, first);

            // Assert.
            using var scope = new AssertionScope();
            original.StatusCode.Should().Be(HttpStatusCode.OK);
            other.StatusCode.Should().Be(HttpStatusCode.OK);
            repeated.StatusCode.Should().Be(HttpStatusCode.OK);
            TelegramApi.Replies.Select(reply => reply.GetProperty("chat_id").GetInt64())
                .Should().Equal(firstChat, secondChat);
            foreach (JsonElement reply in TelegramApi.Replies)
            {
                reply.GetProperty("text").GetString().Should().StartWith("Hello!");
            }
        }

        [Fact]
        public async Task Post_DuplicateWhileTheFirstReplyIsPending_SendsOnlyOneGreeting()
        {
            // Arrange.
            var update = new TelegramMessage(7601, "/start").ToCommandUpdate(updateId: 12, messageId: 41);
            var sending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var timeout = TimeSpan.FromSeconds(15);
            var api = TelegramApi;
            api.BeforeFirstReply = () =>
            {
                sending.TrySetResult();
                return release.Task;
            };

            // Act.
            var first = Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, update);
            HttpStatusCode repeatedStatus;
            bool firstFinished;
            try
            {
                await sending.Task.WaitAsync(timeout);
                using var repeated = await Client.PostAsJsonAsync(TelegramWebApplicationFactory.UpdatePath, update)
                    .WaitAsync(timeout);
                repeatedStatus = repeated.StatusCode;
                firstFinished = first.IsCompleted;
            }
            finally
            {
                release.TrySetResult();
            }

            using var response = await first.WaitAsync(timeout);

            // Assert.
            using var scope = new AssertionScope();
            firstFinished.Should().BeFalse();
            repeatedStatus.Should().Be(HttpStatusCode.OK);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            api.Calls.Should().Equal("sendMessage");
            api.Replies.Should().ContainSingle();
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
