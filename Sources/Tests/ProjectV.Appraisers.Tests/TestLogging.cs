using System.Runtime.CompilerServices;
using NLog;
using NLog.Config;

namespace ProjectV.Appraisers.Tests
{
    internal static class TestLogging
    {
        [ModuleInitializer]
        public static void Initialize()
        {
            // Keep the manager from loading the application log targets in the test process.
            LogManager.Configuration = new LoggingConfiguration();
        }
    }
}
