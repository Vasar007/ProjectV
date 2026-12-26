using System;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.TelegramBotWebService.v1.Domain.Polling;

namespace ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram
{
    internal sealed class StubFailedBotPolling : IBotPolling
    {
        private readonly TaskCompletionSource _polling = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public StubFailedBotPolling()
        {
        }

        public Task StartReceivingUpdatesAsync(CancellationToken cancellationToken)
        {
            return _polling.Task.WaitAsync(cancellationToken);
        }

        public void Fail(Exception error)
        {
            _polling.SetException(error);
        }
    }
}
