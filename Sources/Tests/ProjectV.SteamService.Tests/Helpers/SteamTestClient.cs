using System;
using System.Net.Http;
using ProjectV.ContractTests;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal static class SteamTestClient
    {
        public static SteamApiClient Create(StubSteamCatalogHandler catalog, ContractServer? server)
        {
            HttpMessageHandler? store = null;
            try
            {
                catalog.CancelAfter(ContractServer.Timeout);
                // Without a local store, reject every request on the second transport.
                store = server is null
                    ? new StubSteamCatalogHandler([])
                    : new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false };
                return new SteamApiClient(CatalogResponse.ApiKey, config =>
                {
                    config.RetryAttempts = 0;
                    if (server is not null)
                    {
                        config.SteamStoreBaseUrl = server.Address.GetLeftPart(UriPartial.Authority);
                    }

                    return SteamWebApiLib.SteamApiClient.CreateWithHandlers(config, store, catalog);
                });
            }
            catch
            {
                // The SDK owns both handlers only after successful construction.
                store?.Dispose();
                catalog.Dispose();
                throw;
            }
        }
    }
}
