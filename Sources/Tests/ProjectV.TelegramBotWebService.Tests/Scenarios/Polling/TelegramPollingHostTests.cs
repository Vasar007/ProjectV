using System;
using System.Text.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.TelegramBotWebService.Options;
using ProjectV.TelegramBotWebService.Tests.Scenarios.Infrastructure;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    public sealed class TelegramPollingHostTests : ScenarioBaseTest
    {
        private const long ChatId = 78321;

        public TelegramPollingHostTests()
            : base(TelegramBotWebServiceWorkingMode.PollingViaHostedService, [CreateStartCommand(ChatId)])
        {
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
    }
}
