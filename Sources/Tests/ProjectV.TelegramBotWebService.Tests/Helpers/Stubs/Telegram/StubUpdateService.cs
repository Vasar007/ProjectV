using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.TelegramBotWebService.v1.Domain;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;

namespace ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram
{
    internal sealed class StubUpdateService : IUpdateService
    {
        public List<Update> Updates { get; } = new();

        public StubUpdateService()
        {
        }

        public Task HandleUpdateAsync(Update update, CancellationToken cancellationToken = default)
        {
            Updates.Add(update);
            return Task.CompletedTask;
        }

        public Task HandlePollingErrorAsync(Exception exception, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task HandleErrorAsync(
            Exception exception,
            HandleErrorSource source,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public void Dispose()
        {
        }
    }
}
