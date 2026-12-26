using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.SteamService
{
    /// <summary>
    /// Checks the complete store reply before the SDK converts individual game fields.
    /// A cut reply can fail at the same field as a game with an unsupported age or price.
    /// </summary>
    internal sealed class SteamStoreReplyHandler : DelegatingHandler
    {
        public SteamStoreReplyHandler(HttpMessageHandler innerHandler)
            : base(innerHandler)
        {
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) return response;

            try
            {
                // The SDK reads the same buffered content as text after this check.
                await response.Content.LoadIntoBufferAsync(cancellationToken);
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    throw new JsonException("Steam returned no details object.");
                }

                return response;
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }
    }
}
