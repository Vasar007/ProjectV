using System.Runtime.CompilerServices;
using NLog;
using NLog.Config;

namespace ProjectV.Tests
{
    internal static class TestLogging
    {
        // Keep application log targets out of test runs.
        [ModuleInitializer]
        public static void Initialize()
        {
            LogManager.Configuration = new LoggingConfiguration();
        }
    }
}
