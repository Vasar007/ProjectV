using System;
using System.Threading.Tasks;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace ProjectV.TelegramBotWebService.Tests.Helpers.Logging
{
    /// <summary>
    /// Captures the first error that one application type logs.
    /// </summary>
    internal sealed class ApplicationErrorLog : IDisposable
    {
        private readonly TaskCompletionSource<Exception?> _firstError =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly LoggingConfiguration? _previousConfiguration = LogManager.Configuration;

        public Task<Exception?> FirstError => _firstError.Task;

        public ApplicationErrorLog(Type source)
        {
            var target = new MethodCallTarget(
                "first-error",
                (logEvent, _) => _firstError.TrySetResult(logEvent.Exception)
            );
            var configuration = new LoggingConfiguration();
            configuration.AddRule(LogLevel.Error, LogLevel.Fatal, target, source.FullName!);
            LogManager.Configuration = configuration;
        }

        public void Dispose()
        {
            LogManager.Configuration = _previousConfiguration;
        }
    }
}
