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
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;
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
        private const int MessageLimit = 4096;
        private const string RequestCommand = "/request";
        private const string ServicePrompt = "Enter service name.";
        private const string ResultsHeader = "Results:";
        private const string CancelCommand = "/cancel";
        private const int FirstRating = 8;
        private const int SecondRating = 6;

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
            const string noRequest = "No request to cancel.";
            using var api = new StubTelegramApi(
                CreateUpdate(InitialOffset, FirstChat, RequestCommand),
                CreateUpdate(InitialOffset + 1, SecondChat, CancelCommand),
                CreateUpdate(InitialOffset + 2, FirstChat, CancelCommand),
                CreateUpdate(InitialOffset + 3, FirstChat, CancelCommand)
            );

            // Act.
            await RunBatchAsync(api);

            // Assert.
            api.Replies.Should().SatisfyRespectively(
                reply => AssertReply(reply, FirstChat, ServicePrompt),
                reply => AssertReply(reply, SecondChat, noRequest),
                reply => AssertReply(reply, FirstChat, "Cancel the operation."),
                reply => AssertReply(reply, FirstChat, noRequest)
            );
        }

        [Fact]
        public async Task Polling_RestartAfterServiceChoice_SubmitsOnlyTheNewServiceAndTitle()
        {
            // Arrange.
            const string title = "Arrival";
            var result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var api = new StubTelegramApi(
                CreateUpdate(InitialOffset, FirstChat, RequestCommand),
                CreateUpdate(InitialOffset + 1, FirstChat, "TMDb"),
                CreateUpdate(InitialOffset + 2, SecondChat, RequestCommand),
                CreateUpdate(InitialOffset + 3, FirstChat, RequestCommand),
                CreateUpdate(InitialOffset + 4, SecondChat, "Steam"),
                CreateUpdate(InitialOffset + 5, FirstChat, "OMDb"),
                CreateUpdate(InitialOffset + 6, FirstChat, title)
            )
            {
                OnReply = reply =>
                {
                    var text = reply.GetProperty("text").GetString()!;
                    if (text.StartsWith(ResultsHeader, StringComparison.Ordinal))
                    {
                        result.TrySetResult(text);
                    }
                },
            };
            var client = new StubCommunicationServiceClient { Response = CreateResponse(new[] { title }) };
            var options = CreateOptions();
            using var bot = CreateBotService(api, options);
            using var updates = CreateUpdateService(bot, options, client);

            // Act.
            foreach (var update in await bot.GetUpdatesAsync(offset: InitialOffset))
            {
                await updates.HandleUpdateAsync(update);
            }
            var resultText = await result.Task.WaitAsync(TimeSpan.FromSeconds(15));

            // Assert.
            var job = client.StartedJob;
            job.Should().NotBeNull();
            job!.ThingNames.Should().Equal(title);
            job.Requirements.Services.Should().Equal("Omdb");
            job.Requirements.Appraisals.Should().Equal("OmdbCommon");
            resultText.Should().Be(ResultsHeader + Environment.NewLine + ExpectedRatingLine(title));
            api.Replies.Should().SatisfyRespectively(
                reply => AssertReply(reply, FirstChat, ServicePrompt),
                reply => AssertReply(reply, FirstChat, "Enter data for Tmdb."),
                reply => AssertReply(reply, SecondChat, ServicePrompt),
                reply => AssertReply(reply, FirstChat, ServicePrompt),
                reply => AssertReply(reply, SecondChat, "Enter data for Steam."),
                reply => AssertReply(reply, FirstChat, "Enter data for Omdb."),
                reply => AssertReply(reply, FirstChat, "Send request to process data."),
                reply => AssertReply(reply, FirstChat, ResultsHeader)
            );
        }

        [Fact]
        public async Task Polling_RestartInGroup_KeepsTheOtherSendersRequest()
        {
            // Arrange.
            const long group = -9876;
            const long alice = 42;
            const long bob = 73;
            using var api = new StubTelegramApi(
                CreateUpdate(InitialOffset, group, RequestCommand, alice),
                CreateUpdate(InitialOffset + 1, group, "TMDb", alice),
                CreateUpdate(InitialOffset + 2, group, RequestCommand, bob),
                CreateUpdate(InitialOffset + 3, group, RequestCommand, alice),
                CreateUpdate(InitialOffset + 4, group, CancelCommand, alice),
                CreateUpdate(InitialOffset + 5, group, "OMDb", bob)
            );

            // Act.
            await RunBatchAsync(api);

            // Assert.
            api.Replies.Should().HaveCount(6);
            AssertReply(api.Replies[4], group, "Cancel the operation.");
            AssertReply(api.Replies[5], group, "Enter data for Omdb.");
        }

        #endregion

        #region ScheduleRequestAsync Tests

        [Fact]
        public async Task ScheduleRequestAsync_LongBatch_SendsEveryRatingInOrder()
        {
            // Arrange.
            var titles = Enumerable.Range(1, 200).Select(i => $"A long movie title number {i}").ToArray();
            var expected = ResultsHeader + Environment.NewLine + string.Concat(titles.Select(ExpectedRatingLine));

            // Act.
            var messages = await SendRatingsAsync(titles);

            // Assert.
            AssertRatings(messages, expected);
            messages.Should().OnlyContain(text => text.EndsWith(Environment.NewLine, StringComparison.Ordinal));
        }

        [Fact]
        public async Task ScheduleRequestAsync_LongTitle_KeepsTheEmojiAtTheBoundaryIntact()
        {
            // Arrange.
            var header = ResultsHeader + Environment.NewLine;
            var title = new string('x', MessageLimit - header.Length - 1) + "🎬";
            var expected = header + ExpectedRatingLine(title);

            // Act.
            var messages = await SendRatingsAsync(new[] { title });

            // Assert.
            AssertRatings(messages, expected);
        }

        #endregion

        #region Helper Methods

        private static string ExpectedRatingLine(string title)
        {
            return $"{title} — {FirstRating}| {SecondRating}{Environment.NewLine}";
        }

        private static void AssertRatings(string[] messages, string expected)
        {
            messages.Select(text => text.Length).Should().OnlyContain(length => length > 0 && length <= MessageLimit);
            messages.Should().OnlyContain(text => !string.IsNullOrWhiteSpace(text) && !char.IsHighSurrogate(text[text.Length - 1]));
            string.Concat(messages).Should().Be(expected);
        }

        private static ProcessingResponse CreateResponse(string[] titles)
        {
            return new ProcessingResponse
            {
                Metadata = new ProcessingResponseMetadata { ResultStatus = ServiceStatus.Ok },
                RatingDataContainers = titles.Select((title, index) =>
                {
                    var info = new BasicInfo(index, title, voteCount: 1, voteAverage: 7);
                    return new[]
                    {
                        new RatingDataContainer(info, FirstRating, Guid.NewGuid()),
                        new RatingDataContainer(info, SecondRating, Guid.NewGuid()),
                    };
                }).ToArray(),
            };
        }

        private static async Task<string[]> SendRatingsAsync(string[] titles)
        {
            using var api = new StubTelegramApi();
            using var bot = CreateBotService(api, CreateOptions());
            var client = new StubCommunicationServiceClient { Response = CreateResponse(titles) };
            using var receiver = new ProcessingResponseReceiver(client);
            var job = new StartJobParamsRequest { ThingNames = titles };
            await receiver.ScheduleRequestAsync(bot, FirstChat, job, CancellationToken.None);
            api.Replies.Should().OnlyContain(reply => reply.GetProperty("chat_id").GetInt64() == FirstChat);
            return api.Replies.Select(reply => reply.GetProperty("text").GetString()!).ToArray();
        }

        private static object CreateUpdate(int updateId, long chatId, string? text, long? senderId = null)
        {
            return new
            {
                update_id = updateId,
                message = CreateMessage(updateId + 1000, chatId, text, senderId),
            };
        }

        private static object CreateMessage(int messageId, long chatId, string? text, long? senderId = null)
        {
            return new
            {
                message_id = messageId,
                date = StubTelegramApi.MessageDate,
                chat = new { id = chatId, type = senderId is null ? "private" : "group" },
                from = senderId is null ? null : new { id = senderId, first_name = "Test", is_bot = false },
                text,
            };
        }

        private static async Task<bool> RunBatchAsync(StubTelegramApi api)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var options = CreateOptions();
            using var bot = CreateBotService(api, options);
            using var updates = CreateUpdateService(bot, options, new StubCommunicationServiceClient());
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
            IOptions<TelegramBotWebServiceOptions> options,
            StubCommunicationServiceClient client)
        {
            var text = new TelegramTextProcessor(options);
            var receiver = new ProcessingResponseReceiver(client);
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
