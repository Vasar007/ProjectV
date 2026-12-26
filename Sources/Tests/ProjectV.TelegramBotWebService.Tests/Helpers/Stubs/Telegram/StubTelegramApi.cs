using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.TelegramBotWebService.Tests.Helpers.Stubs.Telegram
{
    internal sealed class StubTelegramApi : HttpMessageHandler, IHttpClientFactory
    {
        public const int MessageDate = 1700000000;
        public static string BotToken { get; } = "123456:" + new string('a', 35);

        private readonly object[] _updates;
        private readonly TaskCompletionSource<CancellationToken> _nextPoll =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Number of calls to answer with an error before a method starts to work.
        /// </summary>
        public Dictionary<string, int> Failures { get; } = new();

        public List<string> Calls { get; } = new();
        public List<JsonElement> Polls { get; } = new();
        public List<JsonElement> Replies { get; } = new();
        public Func<Task>? BeforeFirstReply { get; set; }
        public Action<JsonElement>? OnReply { get; init; }
        public JsonElement WebhookDeletion { get; private set; }
        public Uri? WebhookAddress { get; private set; }

        public Task<CancellationToken> NextPoll => _nextPoll.Task;

        public StubTelegramApi(params object[] updates)
        {
            _updates = updates;
        }

        public HttpClient CreateClient(string name)
        {
            return new HttpClient(this, disposeHandler: false);
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            string method = request.RequestUri!.Segments[^1];
            Calls.Add(method);
            if (Failures.TryGetValue(method, out int failuresLeft) && failuresLeft > 0)
            {
                Failures[method] = failuresLeft - 1;
                return RespondWithError();
            }

            if (method == "getWebhookInfo")
            {
                return Respond(new { url = WebhookAddress, has_custom_certificate = false, pending_update_count = 0 });
            }

            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            switch (method)
            {
                case "setWebhook":
                    WebhookAddress = new Uri(body.GetProperty("url").GetString()!);
                    return Respond(true);

                case "deleteWebhook":
                    WebhookAddress = null;
                    WebhookDeletion = body;
                    return Respond(true);

                case "getUpdates":
                    Polls.Add(body);
                    if (Polls.Count == 1)
                    {
                        return Respond(_updates);
                    }

                    // Leave the next poll open until the hosted service stops.
                    _nextPoll.TrySetResult(cancellationToken);
                    var pending = new TaskCompletionSource<HttpResponseMessage>(
                        TaskCreationOptions.RunContinuationsAsynchronously);
                    return await pending.Task.WaitAsync(cancellationToken);

                case "sendMessage":
                    Replies.Add(body);
                    if (Replies.Count == 1 && BeforeFirstReply is not null)
                    {
                        await BeforeFirstReply().WaitAsync(cancellationToken);
                    }

                    OnReply?.Invoke(body);
                    return Respond(new
                    {
                        message_id = Replies.Count,
                        date = MessageDate,
                        chat = new { id = body.GetProperty("chat_id"), type = "private" }
                    });

                default:
                    var error = new InvalidOperationException($"Unexpected Telegram request: {method}");
                    _nextPoll.TrySetException(error);
                    throw error;
            }
        }

        private static HttpResponseMessage Respond(object result)
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true, result })
            };
        }

        private static HttpResponseMessage RespondWithError()
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = JsonContent.Create(new { ok = false, error_code = 401, description = "Unauthorized" })
            };
        }
    }
}
