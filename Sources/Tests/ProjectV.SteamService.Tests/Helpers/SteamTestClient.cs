using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.ContractTests;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal static class SteamTestClient
    {
        public static SteamApiClient WithStoreFailure(Exception error)
        {
            return new SteamApiClient(CatalogResponse.ApiKey, config =>
            {
                config.RetryAttempts = 0;
                return (new FailedRequest(error), new StubSteamCatalogHandler(Array.Empty<CatalogResponse>()));
            });
        }

        public static SteamApiClient Create(StubSteamCatalogHandler catalog, ContractServer? server)
        {
            return new SteamApiClient(CatalogResponse.ApiKey, config =>
            {
                try
                {
                    catalog.CancelAfter(ContractServer.Timeout);
                    config.RetryAttempts = 0;
                    if (server is null)
                    {
                        // This test must never ask the store for a game.
                        return (new StubSteamCatalogHandler(Array.Empty<CatalogResponse>()), catalog);
                    }

                    config.SteamStoreBaseUrl = server.Address.GetLeftPart(UriPartial.Authority);
                    return (new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false }, catalog);
                }
                catch
                {
                    catalog.Dispose();
                    throw;
                }
            });
        }

        private sealed class FailedRequest : HttpMessageHandler
        {
            private readonly Exception _error;

            public FailedRequest(Exception error)
            {
                _error = error;
            }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken
            )
            {
                return Task.FromException<HttpResponseMessage>(_error);
            }
        }
    }
}
