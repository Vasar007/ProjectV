using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.SteamService.Models;
using WireMock.RequestBuilders;

namespace ProjectV.SteamService.Tests.Helpers
{
    internal sealed record SteamCall(SteamGameInfo? Game, CultureInfo Caller, CultureInfo AfterCall);

    internal sealed class SteamDetailsFixture : IDisposable
    {
        private readonly CancellationTokenSource _timeout;

        public ContractServer Server { get; }
        public SteamApiClient Client { get; }
        public CancellationToken Token => _timeout.Token;

        public SteamDetailsFixture(int appId, string fixture, SteamResponseLanguage language)
        {
            Server = ContractServer.Start(
                Request.Create().UsingGet().WithPath("/api/appdetails")
                    .WithParam("appids", appId.ToString(CultureInfo.InvariantCulture))
                    .WithParam("cc", "US")
                    .WithParam("l", language.ToString().ToLowerInvariant()),
                fixture
            );
            try
            {
                _timeout = new CancellationTokenSource(ContractServer.Timeout);
                Client = new SteamApiClient(CreateConfig(Server, "test-key"));
            }
            catch
            {
                _timeout?.Dispose();
                Server.Dispose();
                throw;
            }
        }

        internal static SteamWebApiLib.SteamApiConfig CreateConfig(ContractServer server, string apiKey)
        {
            string authority = server.Address.GetLeftPart(UriPartial.Authority);
            return new SteamWebApiLib.SteamApiConfig
            {
                ApiKey = apiKey,
                SteamPoweredBaseUrl = authority,
                SteamStoreBaseUrl = authority,
                RetryAttempts = 0,
            };
        }

        public static async Task<SteamCall> InCultureAsync(string cultureName, Func<Task<SteamGameInfo?>> getGame)
        {
            var previous = CultureInfo.CurrentCulture;
            var caller = CultureInfo.GetCultureInfo(cultureName);
            try
            {
                CultureInfo.CurrentCulture = caller;
                var game = await getGame();
                return new SteamCall(game, caller, CultureInfo.CurrentCulture);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        public void Dispose()
        {
            using (Server)
            using (_timeout)
            {
                Client.Dispose();
            }
        }
    }
}
