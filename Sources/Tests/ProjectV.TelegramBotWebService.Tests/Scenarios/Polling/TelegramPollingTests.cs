using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Internal;
using ProjectV.Models.WebServices.Requests;
using ProjectV.Models.WebServices.Responses;
using Xunit;
using static ProjectV.TelegramBotWebService.Tests.Scenarios.Polling.PollingFixture;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    [Trait("Category", "Integration")]
    public sealed class TelegramPollingTests
    {
        private const long FirstChat = 8145;
        private const long SecondChat = 9603;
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
            await using var fixture = new PollingFixture([
                new(InitialOffset, FirstChat, StartCommand),
                new(49, SecondChat, "/help"),
                new(lastUpdateId, FirstChat, "Hello there"),
            ]);
            var api = fixture.Api;

            // Act.
            await fixture.Processor.StartAsync(CancellationToken.None);
            var nextRequest = await api.NextPoll.WaitAsync(fixture.Timeout);
            await fixture.Processor.StopAsync(fixture.Timeout);
            await fixture.Processor.ExecuteTask!.WaitAsync(fixture.Timeout);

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
            // Disposing the HTTP client also cancels requests. Observe StopAsync first.
            nextRequest.IsCancellationRequested.Should().BeTrue();
            AssertReply(api.Replies[0], FirstChat, Greeting);
            AssertReply(api.Replies[1], SecondChat, "Usage:");
            AssertReply(api.Replies[2], FirstChat, "Invalid message.");
        }

        [Fact]
        public async Task Polling_IgnoresEditedAndNonTextMessagesAndStillProcessesTheNextCommand()
        {
            // Arrange.
            await using var fixture = new PollingFixture([
                new(InitialOffset, FirstChat, StartCommand, Edited: true),
                new(InitialOffset + 1, FirstChat, Text: null),
                new(InitialOffset + 2, SecondChat, StartCommand + " welcome"),
            ]);
            var api = fixture.Api;

            // Act.
            await fixture.Processor.StartAsync(CancellationToken.None);
            await api.NextPoll.WaitAsync(fixture.Timeout);

            // Assert.
            JsonElement reply = api.Replies.Should().ContainSingle().Which;
            AssertReply(reply, SecondChat, Greeting);
        }

        [Fact]
        public async Task Polling_CancelOnlyClearsThePendingRequestForItsOwnChat()
        {
            // Arrange.
            const string noRequest = "No request to cancel.";
            await using var fixture = new PollingFixture([
                new(InitialOffset, FirstChat, RequestCommand),
                new(InitialOffset + 1, SecondChat, CancelCommand),
                new(InitialOffset + 2, FirstChat, CancelCommand),
                new(InitialOffset + 3, FirstChat, CancelCommand),
            ]);
            var api = fixture.Api;

            // Act.
            await fixture.Processor.StartAsync(CancellationToken.None);
            await api.NextPoll.WaitAsync(fixture.Timeout);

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
            var ratings = new RatingBatch([title], FirstRating, SecondRating);
            await using var fixture = new PollingFixture(
                [
                    new(InitialOffset, FirstChat, RequestCommand),
                    new(InitialOffset + 1, FirstChat, "TMDb"),
                    new(InitialOffset + 2, SecondChat, RequestCommand),
                    new(InitialOffset + 3, FirstChat, RequestCommand),
                    new(InitialOffset + 4, SecondChat, "Steam"),
                    new(InitialOffset + 5, FirstChat, "OMDb"),
                    new(InitialOffset + 6, FirstChat, title),
                ],
                ratings
            );
            var api = fixture.Api;

            // Act.
            foreach (var update in await fixture.Bot.GetUpdatesAsync(offset: InitialOffset))
            {
                await fixture.Updates.HandleUpdateAsync(update);
            }
            var resultText = await fixture.Result.WaitAsync(fixture.Timeout);

            // Assert.
            var job = fixture.Client.StartedJob;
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
            await using var fixture = new PollingFixture([
                new(InitialOffset, group, RequestCommand, alice),
                new(InitialOffset + 1, group, "TMDb", alice),
                new(InitialOffset + 2, group, RequestCommand, bob),
                new(InitialOffset + 3, group, RequestCommand, alice),
                new(InitialOffset + 4, group, CancelCommand, alice),
                new(InitialOffset + 5, group, "OMDb", bob),
            ]);
            var api = fixture.Api;

            // Act.
            await fixture.Processor.StartAsync(CancellationToken.None);
            await api.NextPoll.WaitAsync(fixture.Timeout);

            // Assert.
            api.Replies.Should().HaveCount(6);
            AssertReply(api.Replies[4], group, "Cancel the operation.");
            AssertReply(api.Replies[5], group, "Enter data for Omdb.");
        }

        [Theory]
        [InlineData("deleteWebhook")]
        [InlineData("getUpdates")]
        public async Task Polling_FirstCallFails_WaitsAndThenProcessesTheCommand(string method)
        {
            // Arrange.
            var shortestWait = TimeSpan.FromSeconds(1);
            await using var fixture = new PollingFixture([
                new(InitialOffset, FirstChat, StartCommand),
            ]);
            var api = fixture.Api;
            api.Failures[method] = 1;
            var watch = Stopwatch.StartNew();

            // Act.
            await fixture.Processor.StartAsync(CancellationToken.None);
            await api.NextPoll.WaitAsync(fixture.Timeout);

            // Assert.
            watch.Elapsed.Should().BeGreaterThan(shortestWait);
            JsonElement reply = api.Replies.Should().ContainSingle().Which;
            AssertReply(reply, FirstChat, Greeting);
        }

        #endregion

        #region ScheduleRequestAsync Tests

        [Fact]
        public async Task ScheduleRequestAsync_LongBatch_SendsEveryRatingInOrder()
        {
            // Arrange.
            var titles = Enumerable.Range(1, 200).Select(i => $"A long movie title number {i}").ToArray();
            var expected = ResultsHeader + Environment.NewLine + string.Concat(titles.Select(ExpectedRatingLine));
            await using var fixture = new PollingFixture([], new RatingBatch(titles, FirstRating, SecondRating));
            var job = new StartJobParamsRequest { ThingNames = titles };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            fixture.Api.Replies.Should().OnlyContain(reply => reply.GetProperty("chat_id").GetInt64() == FirstChat);
            var messages = fixture.Api.Replies.Select(reply => reply.GetProperty("text").GetString()!).ToArray();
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
            await using var fixture = new PollingFixture([], new RatingBatch([title], FirstRating, SecondRating));
            var job = new StartJobParamsRequest { ThingNames = [title] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            fixture.Api.Replies.Should().OnlyContain(reply => reply.GetProperty("chat_id").GetInt64() == FirstChat);
            var messages = fixture.Api.Replies.Select(reply => reply.GetProperty("text").GetString()!).ToArray();
            AssertRatings(messages, expected);
        }

        [Fact]
        public async Task ScheduleRequestAsync_NoRatings_SaysThatNothingWasFound()
        {
            // Arrange.
            const string expected = "No ratings were found for the requested titles.";
            await using var fixture = new PollingFixture([], new RatingBatch([], FirstRating, SecondRating));
            var job = new StartJobParamsRequest { ThingNames = ["Unknown title"] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            JsonElement reply = fixture.Api.Replies.Should().ContainSingle().Which;
            reply.GetProperty("text").GetString().Should().Be(expected);
        }

        [Fact]
        public async Task ScheduleRequestAsync_FailedJobWithoutRatings_ReportsTheFailure()
        {
            // Arrange.
            await using var fixture = new PollingFixture([], new RatingBatch([], FirstRating, SecondRating));
            fixture.Client.Response!.Metadata.ResultStatus = ServiceStatus.Error;
            var job = new StartJobParamsRequest { ThingNames = ["Unknown title"] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            JsonElement reply = fixture.Api.Replies.Should().ContainSingle().Which;
            reply.GetProperty("text").GetString().Should().Be("Cannot process request. Error: The rating job failed.");
        }

        [Fact]
        public async Task ScheduleRequestAsync_ServiceUnavailable_ReportsTheServiceError()
        {
            // Arrange.
            await using var fixture = new PollingFixture([]);
            fixture.Client.Error = new ErrorResponse { ErrorMessage = "Service unavailable." };
            var job = new StartJobParamsRequest { ThingNames = ["Unknown title"] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            JsonElement reply = fixture.Api.Replies.Should().ContainSingle().Which;
            reply.GetProperty("text").GetString().Should().Be(
                "Cannot process request. Error: Processing request to service failed: Service unavailable."
            );
        }

        [Fact]
        public async Task ScheduleRequestAsync_FewerRatingsThanTitles_ShowsBothCounts()
        {
            // Arrange.
            const string title = "Arrival";
            var expected = ResultsHeader + Environment.NewLine + ExpectedRatingLine(title) +
                "Titles in the request: 3. Works with a rating: 1." + Environment.NewLine;
            await using var fixture = new PollingFixture([], new RatingBatch([title], FirstRating, SecondRating));
            var job = new StartJobParamsRequest { ThingNames = [title, "Unknown title", "Up"] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            JsonElement reply = fixture.Api.Replies.Should().ContainSingle().Which;
            reply.GetProperty("text").GetString().Should().Be(expected);
        }

        [Fact]
        public async Task ScheduleRequestAsync_RepeatedAndBlankTitles_ShowsOnlyTheRatings()
        {
            // Arrange.
            const string title = "Arrival";
            var expected = ResultsHeader + Environment.NewLine + ExpectedRatingLine(title);
            await using var fixture = new PollingFixture([], new RatingBatch([title], FirstRating, SecondRating));
            var job = new StartJobParamsRequest { ThingNames = [title, title, $" {title} ", " "] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            JsonElement reply = fixture.Api.Replies.Should().ContainSingle().Which;
            reply.GetProperty("text").GetString().Should().Be(expected);
        }

        [Fact]
        public async Task ScheduleRequestAsync_TwoWorksWithOneTitle_ShowsOneLineForEachWork()
        {
            // Arrange.
            const string title = "Dune";
            var expected = ResultsHeader + Environment.NewLine + ExpectedRatingLine(title) + ExpectedRatingLine(title);
            await using var fixture = new PollingFixture([], new RatingBatch([title, title], FirstRating, SecondRating));
            var job = new StartJobParamsRequest { ThingNames = [title, "Dune 1984"] };

            // Act.
            await fixture.Receiver.ScheduleRequestAsync(fixture.Bot, FirstChat, job, CancellationToken.None);

            // Assert.
            JsonElement reply = fixture.Api.Replies.Should().ContainSingle().Which;
            reply.GetProperty("text").GetString().Should().Be(expected);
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

        private static void AssertReply(JsonElement reply, long chatId, string prefix)
        {
            reply.GetProperty("chat_id").GetInt64().Should().Be(chatId);
            reply.GetProperty("text").GetString().Should().StartWith(prefix);
        }

        #endregion
    }
}
