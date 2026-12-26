using System;
using System.Threading.Tasks;
using Acolyte.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using ProjectV.Logging;

namespace ProjectV.CommunicationWebService
{
    public static class Program
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor(typeof(Program));


        private static async Task<int> Main(string[] args)
        {
            try
            {
                _logger.PrintHeader("Communication web service started.");

                var host = Host
                    .CreateDefaultBuilder(args)
                    .ConfigureWebHostDefaults(webBuilder => webBuilder.UseStartup<Startup>())
                    .Build();

                // Run the host, and start accepting requests.
                // There's an async overload, so we may as well use it.
                await host.RunAsync();

                return ExitCodes.Success;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Exception occurred in {nameof(Main)} method.");
                return ExitCodes.Fail;
            }
            finally
            {
                _logger.PrintFooter("Communication web service stopped.");
            }
        }
    }
}
