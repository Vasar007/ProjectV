using System;
using System.IO;
using NLog;

namespace ProjectV.Core.Tests.Helpers.Logging
{
    internal sealed class ApplicationLogScope : IDisposable
    {
        public string ConfigurationPath { get; } = Path.Combine(AppContext.BaseDirectory, "NLog.config");

        public LogFactory Factory { get; } = new LogFactory();

        public void Dispose()
        {
            Factory.Dispose();
        }
    }
}
