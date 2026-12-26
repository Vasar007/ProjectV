using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace ProjectV.Core.Tests.Helpers.Logging
{
    /// <summary>
    /// Captures the messages of all application loggers. Use it only in a collection without parallel tests.
    /// </summary>
    internal sealed class LogCaptureScope : IDisposable
    {
        private readonly LoggingConfiguration? _previous = LogManager.Configuration;
        private readonly MemoryTarget _target = new("capture") { Layout = "${message}" };

        public IReadOnlyList<string> Messages => _target.Logs.ToList();

        public LogCaptureScope()
        {
            var configuration = new LoggingConfiguration();
            configuration.AddRuleForAllLevels(_target);
            LogManager.Configuration = configuration;
        }

        public void Dispose()
        {
            LogManager.Configuration = _previous;
        }
    }
}
