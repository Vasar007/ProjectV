using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.SteamService.Models;

namespace ProjectV.SteamService
{
    internal static class SteamCatalog
    {
        private const string Endpoint = "https://api.steampowered.com/IStoreService/GetAppList/v1/";

        private sealed record Envelope([property: JsonPropertyName("response")] Page? Response);

        private sealed record Page(
            [property: JsonPropertyName("apps")] App?[]? Apps,
            [property: JsonPropertyName("have_more_results")] bool HaveMoreResults,
            [property: JsonPropertyName("last_appid")] uint LastAppId
        );

        private sealed record App(
            [property: JsonPropertyName("appid")] int AppId,
            [property: JsonPropertyName("name")] string? Name
        );

        internal static SocketsHttpHandler CreateHandler()
        {
            return new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
            };
        }

        internal static async Task<SteamBriefInfoContainer> LoadAsync(
            HttpClient client,
            string apiKey,
            CancellationToken token
        )
        {
            if (apiKey.Any(c => c is < '!' or > '~'))
            {
                throw new InvalidDataException("The Steam API key contains invalid characters.");
            }

            var apps = new List<SteamBriefInfo>();
            uint cursor = 0;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                string input = JsonSerializer.Serialize(new { last_appid = cursor });
                string url = $"{Endpoint}?input_json={WebUtility.UrlEncode(input)}";
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("x-webapi-key", apiKey);
                using var response = await client.SendAsync(request, token);
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    throw new HttpRequestException("Steam catalog request failed.", null, response.StatusCode);
                }

                var page = await ReadPageAsync(response.Content, token);
                if (page?.Apps is null || (page.HaveMoreResults && page.Apps.Length == 0))
                {
                    throw new InvalidDataException("Steam returned an incomplete catalog page.");
                }

                foreach (var app in page.Apps)
                {
                    if (app is null || app.AppId <= 0 || app.Name is null)
                    {
                        throw new InvalidDataException("Steam returned an invalid catalog entry.");
                    }

                    apps.Add(new SteamBriefInfo(app.AppId, app.Name));
                }

                token.ThrowIfCancellationRequested();
                if (!page.HaveMoreResults) return new SteamBriefInfoContainer(apps);
                if (page.LastAppId <= cursor)
                {
                    throw new InvalidDataException("The Steam catalog cursor did not advance.");
                }

                cursor = page.LastAppId;
            }
        }

        private static async Task<Page?> ReadPageAsync(HttpContent content, CancellationToken token)
        {
            try
            {
                var envelope = await content.ReadFromJsonAsync<Envelope>(JsonSerializerOptions.Default, token);
                return envelope?.Response;
            }
            catch (JsonException)
            {
                throw new InvalidDataException("Steam returned invalid catalog JSON.");
            }
        }
    }
}
