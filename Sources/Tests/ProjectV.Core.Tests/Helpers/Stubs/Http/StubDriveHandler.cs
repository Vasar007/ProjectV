using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Http;

namespace ProjectV.Core.Tests.Helpers.Stubs.Http
{
    internal sealed class StubDriveHandler : HttpMessageHandler, Google.Apis.Http.IHttpClientFactory
    {
        // The client rejects a session on another origin than the first request.
        private static readonly Uri UploadUri =
            new("https://www.googleapis.com/upload/drive/v3/files?uploadType=resumable&upload_id=session");

        private string? _firstPage;
        private string _listing = """{"files":[]}""";
        private HttpStatusCode _listingStatus = HttpStatusCode.OK;

        public Action? OnUpload { get; init; }
        public string Download { get; set; } = string.Empty;
        public HttpStatusCode TransferStatus { get; set; } = HttpStatusCode.OK;

        public string? Query { get; private set; }
        public string? Fields { get; private set; }
        public string? PageToken { get; private set; }
        public string? DownloadPath { get; private set; }
        public HttpMethod? UploadMethod { get; private set; }
        public string? UploadPath { get; private set; }
        public JsonElement Metadata { get; private set; }
        public string? ContentType { get; private set; }
        public string? UploadedCsv { get; private set; }
        public int Requests { get; private set; }

        public void ListFirstPage(string nextPageToken, string? name = null, string? mimeType = null)
        {
            _firstPage = name is null
                ? JsonSerializer.Serialize(new { nextPageToken })
                : JsonSerializer.Serialize(new
                {
                    nextPageToken,
                    files = new[] { new { id = "first", name, mimeType } },
                });
        }

        public void ListFiles(string name, string? mimeType, string otherName = "Film.ratings")
        {
            var listing = new
            {
                files = new[]
                {
                    new { id = "other", name = otherName, mimeType },
                    new { id = "target", name, mimeType },
                },
            };
            _listing = JsonSerializer.Serialize(listing);
        }

        public void FailListing(HttpStatusCode status, string message)
        {
            _listingStatus = status;
            _listing = JsonSerializer.Serialize(new { error = new { code = (int) status, message } });
        }

        public void ReportIncompleteSearch()
        {
            _listing = """{"incompleteSearch":true,"files":[]}""";
        }

        public ConfigurableHttpClient CreateHttpClient(CreateHttpClientArgs args)
        {
            return new ConfigurableHttpClient(new ConfigurableMessageHandler(this));
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            ++Requests;
            Uri uri = request.RequestUri!;
            if (request.Method == HttpMethod.Get && uri.AbsolutePath == "/drive/v3/files")
            {
                var parameters = System.Web.HttpUtility.ParseQueryString(uri.Query);
                Query = parameters["q"];
                Fields = parameters["fields"];
                PageToken = parameters["pageToken"];
                return Requests == 1 && _firstPage is not null ? Json(_firstPage) : Json(_listing, _listingStatus);
            }

            if (request.Method == HttpMethod.Get &&
                uri.AbsolutePath.StartsWith("/drive/v3/files/", StringComparison.Ordinal))
            {
                DownloadPath = System.Web.HttpUtility.UrlDecode(uri.PathAndQuery);
                return new HttpResponseMessage(TransferStatus)
                {
                    Content = new StringContent(Download),
                };
            }

            if (request.Method == HttpMethod.Post || request.Method == HttpMethod.Patch)
            {
                UploadMethod = request.Method;
                UploadPath = uri.AbsolutePath;
                OnUpload?.Invoke();
                ContentType = request.Headers.GetValues("X-Upload-Content-Type").Single();
                string body = await request.Content!.ReadAsStringAsync(cancellationToken);
                Metadata = JsonSerializer.Deserialize<JsonElement>(body);
                var response = Json("{}");
                response.Headers.Location = UploadUri;
                return response;
            }

            if (request.Method == HttpMethod.Put && uri == UploadUri)
            {
                UploadedCsv = await request.Content!.ReadAsStringAsync(cancellationToken);
                return Json(Metadata.GetRawText(), TransferStatus);
            }

            throw new InvalidOperationException($"Unexpected Drive request {request.Method} {uri}");
        }

        private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
