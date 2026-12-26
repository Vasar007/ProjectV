using System;
using System.Collections.Generic;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace ProjectV.OmdbService.Tests.Helpers
{
    internal sealed class LogCapture : IDisposable
    {
        private readonly LoggingConfiguration? _previousConfiguration = LogManager.Configuration;
        private readonly MemoryTarget _target = new("capture")
        {
            Layout = "${level} ${message} ${exception:format=ToString}",
        };

        public IEnumerable<string> Lines => _target.Logs;

        public LogCapture()
        {
            var configuration = new LoggingConfiguration();
            configuration.AddRuleForAllLevels(_target);
            LogManager.Configuration = configuration;
        }

        public void Dispose()
        {
            LogManager.Configuration = _previousConfiguration;
        }
    }
}
