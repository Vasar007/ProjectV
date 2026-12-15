using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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

namespace ProjectV.TelegramBotWebService.Tests.Scenarios.Polling
{
    internal sealed class PollingFixture : IAsyncDisposable
    {
        public const int InitialOffset = 41;
        public const int BatchLimit = 12;

        private readonly TaskCompletionSource<string> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenSource _timeout;

        public CancellationToken Timeout => _timeout.Token;
        public StubTelegramApi Api { get; }
        public StubCommunicationServiceClient Client { get; }
        public BotService Bot { get; }
        public ProcessingResponseReceiver Receiver { get; }
        public UpdateService Updates { get; }
        public PoolingProcessor Processor { get; }
        public Task<string> Result => _result.Task;

        public PollingFixture(PollingUpdate[] updates, RatingBatch? ratings = null)
        {
            var options = CreateOptions();
            var serviceOptions = new ProjectVServiceOptions
            {
                RestApi = new RestApiOptions(),
                HttpClient = new HttpClientOptions { ShouldDisposeHttpClient = true },
            };

            Api = new StubTelegramApi(updates.Select(update => update.ToPayload()).ToArray())
            {
                OnReply = RecordResult,
            };

            // On setup failure, dispose the last service that took ownership of the client.
            IDisposable? owner = null;
            try
            {
                Bot = new BotService(Api, new OptionsWrapper<ProjectVServiceOptions>(serviceOptions), options);
                var response = ratings?.CreateResponse();
                Client = new StubCommunicationServiceClient { Response = response };
                owner = Client;
                Receiver = new ProcessingResponseReceiver(Client);
                owner = Receiver;
                var text = new TelegramTextProcessor(options);
                var handler = new BotMessageHandler(Bot, Receiver, new TelegramUserCache(), text, options);
                owner = handler;
                Updates = new UpdateService(text, handler);
                owner = Updates;
                var polling = new BotPolling(options, Bot, new BotPollingUpdateHandler(Updates));
                Processor = new PoolingProcessor(polling);
                _timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            }
            catch
            {
                Processor?.Dispose();
                owner?.Dispose();
                Bot?.Dispose();
                Api.Dispose();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (Processor.ExecuteTask is { } execution)
                {
                    if (!execution.IsCompleted)
                    {
                        await Processor.StopAsync(Timeout);
                    }

                    await execution.WaitAsync(Timeout);
                }
            }
            finally
            {
                Processor.Dispose();
                Updates.Dispose();
                Bot.Dispose();
                Api.Dispose();
                _timeout.Dispose();
            }
        }

        #region Helper Methods

        private void RecordResult(JsonElement reply)
        {
            var text = reply.GetProperty("text").GetString()!;
            if (text.StartsWith("Results:", StringComparison.Ordinal))
            {
                _result.TrySetResult(text);
            }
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
                        AllowedUpdates = new[] { UpdateType.Message },
                    },
                },
            });
        }

        #endregion
    }
}
