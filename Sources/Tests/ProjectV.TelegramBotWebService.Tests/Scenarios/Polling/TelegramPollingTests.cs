using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.Extensions.Options;
using ProjectV.Configuration.Options;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram;
using ProjectV.TelegramBotWebService.v1.Domain;
using ProjectV.TelegramBotWebService.v1.Domain.Bot;
using ProjectV.TelegramBotWebService.v1.Domain.Handlers;
using ProjectV.TelegramBotWebService.v1.Domain.Polling;
using ProjectV.TelegramBotWebService.v1.Domain.Polling.Handlers;
using ProjectV.TelegramBotWebService.v1.Domain.Receivers;
using ProjectV.TelegramBotWebService.v1.Domain.Services.Hosted;
using ProjectV.TelegramBotWebService.v1.Domain.Text;
using ProjectV.TelegramBotWebService.v1.Domain.Users.Cache;
using Telegram.Bot.Types.Enums;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    [Trait("Category", "Integration")]
    public sealed class TelegramPollingTests
    {
        private const long FirstChat = 8145;
        private const long SecondChat = 9603;
        private const int InitialOffset = 41;
        private const int BatchLimit = 12;
        private const string StartCommand = "/start";
        private const string Greeting = "Hello!";

        public TelegramPollingTests()
        {
        }

        #region Polling Tests

        [Fact]
        public async Task Polling_ProcessesCommandsInOrderAndCancelsTheNextRequestOnStop()
        {
            // Arrange.
            const int lastUpdateId = 57;
            const int expectedNextOffset = 58;
            using var api = new StubTelegramApi(
                CreateUpdate(InitialOffset, FirstChat, StartCommand),
                CreateUpdate(49, SecondChat, "/help"),
                CreateUpdate(lastUpdateId, FirstChat, "Hello there")
            );

            // Act.
            bool nextRequestCancelled = await RunBatchAsync(api);

            // Assert.
            api.Calls.Should().Equal(
                "deleteWebhook", "getUpdates", "sendMessage", "sendMessage", "sendMessage", "getUpdates"
            );
            using var scope = new AssertionScope();
            api.WebhookDeletion.GetProperty("drop_pending_updates").GetBoolean().Should().BeTrue();
            JsonElement firstPoll = api.Polls[0];
            firstPoll.GetProperty("offset").GetInt32().Should().Be(InitialOffset);
            firstPoll.GetProperty("limit").GetInt32().Should().Be(BatchLimit);
            firstPoll.GetProperty("allowed_updates").EnumerateArray()
                .Select(update => update.GetString()).Should().Equal("message");
            api.Polls[1].GetProperty("offset").GetInt32().Should().Be(expectedNextOffset);
            nextRequestCancelled.Should().BeTrue();
            AssertReply(api.Replies[0], FirstChat, Greeting);
            AssertReply(api.Replies[1], SecondChat, "Usage:");
            AssertReply(api.Replies[2], FirstChat, "Invalid message.");
        }

        [Fact]
        public async Task Polling_IgnoresEditedAndNonTextMessagesAndStillProcessesTheNextCommand()
        {
            // Arrange.
            using var api = new StubTelegramApi(
                new { update_id = InitialOffset, edited_message = CreateMessage(1, FirstChat, StartCommand) },
                CreateUpdate(InitialOffset + 1, FirstChat, text: null),
                CreateUpdate(InitialOffset + 2, SecondChat, StartCommand + " welcome")
            );

            // Act.
            await RunBatchAsync(api);

            // Assert.
            JsonElement reply = api.Replies.Should().ContainSingle().Which;
            AssertReply(reply, SecondChat, Greeting);
        }

        [Fact]
        public async Task Polling_CancelOnlyClearsThePendingRequestForItsOwnChat()
        {
            // Arrange.
            const string cancel = "/cancel";
            const string noRequest = "No request to cancel.";
            using var api = new StubTelegramApi(
                CreateUpdate(InitialOffset, FirstChat, "/request"),
                CreateUpdate(InitialOffset + 1, SecondChat, cancel),
                CreateUpdate(InitialOffset + 2, FirstChat, cancel),
                CreateUpdate(InitialOffset + 3, FirstChat, cancel)
            );

            // Act.
            await RunBatchAsync(api);

            // Assert.
            api.Replies.Should().SatisfyRespectively(
                reply => AssertReply(reply, FirstChat, "Enter service name."),
                reply => AssertReply(reply, SecondChat, noRequest),
                reply => AssertReply(reply, FirstChat, "Cancel the operation."),
                reply => AssertReply(reply, FirstChat, noRequest)
            );
        }

        #endregion

        #region Helper Methods

        private static object CreateUpdate(int updateId, long chatId, string? text)
        {
            return new
            {
                update_id = updateId,
                message = CreateMessage(updateId + 1000, chatId, text)
            };
        }

        private static object CreateMessage(int messageId, long chatId, string? text)
        {
            return new
            {
                message_id = messageId,
                date = StubTelegramApi.MessageDate,
                chat = new { id = chatId, type = "private" },
                text
            };
        }

        private static async Task<bool> RunBatchAsync(StubTelegramApi api)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var options = CreateOptions();
            using var bot = CreateBotService(api, options);
            using var updates = CreateUpdateService(bot, options);
            var polling = new BotPolling(options, bot, new BotPollingUpdateHandler(updates));
            using var processor = new PoolingProcessor(polling);
            CancellationToken nextRequest;
            await processor.StartAsync(timeout.Token);
            try
            {
                nextRequest = await api.NextPoll.WaitAsync(timeout.Token);
            }
            finally
            {
                await processor.StopAsync(timeout.Token);
            }

            // Disposing the HTTP client also cancels requests. Check the effect of StopAsync first.
            await processor.ExecuteTask!.WaitAsync(timeout.Token);
            return nextRequest.IsCancellationRequested;
        }

        private static IOptions<TelegramBotWebServiceOptions> CreateOptions()
        {
            return new OptionsWrapper<TelegramBotWebServiceOptions>(new TelegramBotWebServiceOptions
            {
                ServiceApiUrl = "api/v1/update",
                Bot = new BotOptions
                {
                    Token = StubTelegramApi.BotToken,
                    NewLineSeparator = "\n",
                    Webhook = new BotWebhookOptions { DropPendingUpdatesOnDelete = true },
                    Polling = new BotPollingOptions
                    {
                        Offset = InitialOffset,
                        Limit = BatchLimit,
                        AllowedUpdates = new[] { UpdateType.Message }
                    }
                }
            });
        }

        private static BotService CreateBotService(
            IHttpClientFactory factory,
            IOptions<TelegramBotWebServiceOptions> options)
        {
            var serviceOptions = new ProjectVServiceOptions
            {
                RestApi = new RestApiOptions(),
                HttpClient = new HttpClientOptions { ShouldDisposeHttpClient = true }
            };
            return new BotService(factory, new OptionsWrapper<ProjectVServiceOptions>(serviceOptions), options);
        }

        private static UpdateService CreateUpdateService(
            IBotService bot,
            IOptions<TelegramBotWebServiceOptions> options)
        {
            var text = new TelegramTextProcessor(options);
            var receiver = new ProcessingResponseReceiver(new StubCommunicationServiceClient());
            var handler = new BotMessageHandler(bot, receiver, new TelegramUserCache(), text, options);
            return new UpdateService(text, handler);
        }

        private static void AssertReply(JsonElement reply, long chatId, string prefix)
        {
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            reply.GetProperty("text").GetString().Should().StartWith(prefix);
        }

        #endregion
    }
}
