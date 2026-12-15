using System.Net.Http;
using System.Threading.Tasks;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    internal sealed class IndependentGateway : ScenarioBaseTest
    {
        public HttpClient Requests => Client;

        private IndependentGateway()
        {
        }

        public static async Task<IndependentGateway> StartAsync(string accessToken)
        {
            var gateway = new IndependentGateway();
            await gateway.InitializeAsync();
            try
            {
                gateway.Authorize(accessToken);
                return gateway;
            }
            catch
            {
                await gateway.DisposeAsync();
                throw;
            }
        }
    }
}
