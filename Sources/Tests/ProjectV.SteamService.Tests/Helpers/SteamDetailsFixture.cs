using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.ContractTests;
using ProjectV.Models.Data;
using ProjectV.SteamService.Models;
using ProjectV.SteamService.Tests.Helpers.Stubs.Http;
using ProjectV.SteamService.Tests.TestCases;
using WireMock.Matchers.Request;
using WireMock.RequestBuilders;
using static ProjectV.SteamService.Tests.Helpers.Stubs.Http.CatalogResponse;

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
            : this(ContractServer.Start(DetailsRequest(appId, "US", language), fixture))
        {
        }

        private SteamDetailsFixture(ContractServer server)
        {
            Server = server;
            try
            {
                _timeout = new CancellationTokenSource(ContractServer.Timeout);
                Client = SteamTestClient.Create(new StubSteamCatalogHandler([]), Server);
            }
            catch
            {
                _timeout?.Dispose();
                Server.Dispose();
                throw;
            }
        }

        public static SteamDetailsFixture WithAge(int appId, string? age)
        {
            return FromPaidGame(appId, data => data["required_age"] = age);
        }

        public static SteamDetailsFixture WithInvalidGenres(int appId)
        {
            return FromPaidGame(appId, data => data["genres"] = 5);
        }

        public static SteamDetailsFixture WithInvalidReply(int appId, string body)
        {
            var request = DetailsRequest(appId, "US", SteamResponseLanguage.English);
            return new SteamDetailsFixture(ContractServer.StartWithJson(request, body));
        }

        public static SteamDetailsFixture WithUnavailableStore(int appId, SteamResponseLanguage language)
        {
            var request = DetailsRequest(appId, "US", language);
            const string page = "<html>Unavailable</html>";
            return new SteamDetailsFixture(ContractServer.StartWithJson(request, page, HttpStatusCode.ServiceUnavailable));
        }

        public static SteamDetailsFixture WithPrice(int appId, int cents)
        {
            return FromPaidGame(
                appId,
                data => data["price_overview"] = new JsonObject
                {
                    ["currency"] = "USD",
                    ["initial"] = cents,
                    ["final"] = cents,
                    ["discount_percent"] = 0,
                }
            );
        }

        public static SteamDetailsFixture WithoutDetail(int appId, MissingSteamDetail missing)
        {
            return FromPaidGame(
                appId,
                data =>
                {
                    var parent = missing.Parent is null ? data : data[missing.Parent]!.AsObject();
                    if (!parent.Remove(missing.Field))
                    {
                        throw new InvalidDataException($"The fixture does not contain {missing.Field}.");
                    }
                }
            );
        }

        private static SteamDetailsFixture FromPaidGame(int appId, Action<JsonObject> change)
        {
            var sample = SteamGameDetailsCases.PaidGame;
            var response = JsonNode.Parse(ContractServer.ReadFixture(sample.Fixture))!;
            change(response[appId.ToString(CultureInfo.InvariantCulture)]!["data"]!.AsObject());

            var request = DetailsRequest(appId, "US", sample.Language);
            return new SteamDetailsFixture(ContractServer.StartWithJson(request, response.ToJsonString()));
        }

        internal static IRequestMatcher DetailsRequest(int appId, string country, SteamResponseLanguage language)
        {
            return Request.Create().UsingGet().WithPath("/api/appdetails")
                .WithParam("appids", appId.ToString(CultureInfo.InvariantCulture))
                .WithParam("cc", country)
                .WithParam("l", language.ToString().ToLowerInvariant())
                .WithHeader(headers => !headers.Keys.Contains(KeyHeader, StringComparer.OrdinalIgnoreCase))
                .WithUrl(url => !url.Contains(ApiKey, StringComparison.OrdinalIgnoreCase));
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
