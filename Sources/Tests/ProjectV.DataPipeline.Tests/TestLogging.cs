using System.Runtime.CompilerServices;
using NLog;
using NLog.Config;

namespace ProjectV.Tests
{
    internal static class TestLogging
    {
        // Install the test configuration before any manager creates its static logger.
        [ModuleInitializer]
        public static void Initialize()
        {
            LogManager.Configuration = new LoggingConfiguration();
        }
    }
}
