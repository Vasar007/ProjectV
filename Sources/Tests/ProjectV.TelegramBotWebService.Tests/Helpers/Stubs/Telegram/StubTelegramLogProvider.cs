using System;
using Microsoft.Extensions.Logging;

namespace ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram
{
    internal sealed class StubTelegramLogProvider : ILoggerProvider, ILogger
    {
        private volatile bool _containsBotToken;

        public bool ContainsBotToken => _containsBotToken;

        public ILogger CreateLogger(string categoryName)
        {
            return this;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (formatter(state, exception).Contains(StubTelegramApi.BotToken, StringComparison.Ordinal))
            {
                _containsBotToken = true;
            }
        }

        public void Dispose()
        {
        }
    }
}
