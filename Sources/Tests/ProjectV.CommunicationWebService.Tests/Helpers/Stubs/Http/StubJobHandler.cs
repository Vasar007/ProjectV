using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using ProjectV.CommonWebApi.Models;
using ProjectV.Models.Internal;

namespace ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Http
{
    internal sealed class StubJobHandler : HttpMessageHandler
    {
        public const string LoginPath = "/login";
        public const string ConfigurationPath = "/configuration";
        public const string FirstToken = "first-access";
        public const string NewToken = "new-access";

        public List<string> RequestUris { get; } = [];
        public List<string?> JobHeaders { get; } = [];
        public bool CancellationObserved { get; private set; }

        private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> _responses = new();
        private int _logins;
        private Func<HttpResponseMessage>? _nextLogin;
        private string? _configurationFailure;
        private CancellationTokenSource? _caller;

        public void ReturnStatus(HttpStatusCode status)
        {
            _responses.Enqueue(_ => Task.FromResult(new HttpResponseMessage(status)));
        }

        public void ReturnJob(HttpStatusCode status, ServiceStatus result)
        {
            ReturnJson(status, new { Metadata = new { ResultStatus = result.ToString() } });
        }

        public void ReturnJobAfter(TimeSpan delay, HttpStatusCode status, ServiceStatus result)
        {
            _responses.Enqueue(async token =>
            {
                await Task.Delay(delay, token);
                return JsonResponse(status, new { Metadata = new { ResultStatus = result.ToString() } });
            });
        }

        public void ReturnError(HttpStatusCode status, string code, string message)
        {
            ReturnJson(status, new { ErrorCode = code, ErrorMessage = message });
        }

        public void ReturnMiddlewareError(HttpStatusCode status, string message)
        {
            ReturnJson(status, new ErrorDetails((int) status, message));
        }

        public void RejectNextLogin(HttpStatusCode status, string code, string message)
        {
            _nextLogin = () => JsonResponse(status, new { ErrorCode = code, ErrorMessage = message });
        }

        public void ReturnReplacementToken(HttpStatusCode status, string? token)
        {
            _nextLogin = () => JsonResponse(
                status,
                new
                {
                    AccessToken = token is null ? null : new { Token = token, ExpiryDateUtc = DateTime.UtcNow.AddHours(1) },
                }
            );
        }

        public void FailConfiguration(string message)
        {
            _configurationFailure = message;
        }

        public void LoseResponse(string message)
        {
            _responses.Enqueue(_ => throw new HttpRequestException(message));
        }

        public void WaitForTimeout()
        {
            _responses.Enqueue(WaitForCancellationAsync);
        }

        public CancellationToken CancelDuringSubmission()
        {
            _caller ??= new CancellationTokenSource();
            _responses.Enqueue(token =>
            {
                _caller.Cancel();
                CancellationObserved = token.IsCancellationRequested;
                return Task.FromCanceled<HttpResponseMessage>(token);
            });
            return _caller.Token;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _caller?.Dispose();
            }

            base.Dispose(disposing);
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            if (request.Method != HttpMethod.Post)
            {
                throw new InvalidOperationException("Expected a POST request.");
            }

            var uri = request.RequestUri!;
            RequestUris.Add(uri.AbsoluteUri);
            switch (uri.AbsolutePath)
            {
                case LoginPath:
                    ++_logins;
                    if (_logins > 1 && _nextLogin is not null)
                    {
                        return Task.FromResult(_nextLogin());
                    }

                    var now = DateTime.UtcNow;
                    string token = _logins == 1 ? FirstToken : NewToken;
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new
                        {
                            AccessToken = new { Token = token, ExpiryDateUtc = now.AddHours(1) },
                            RefreshToken = new { Token = "refresh", ExpiryDateUtc = now.AddDays(1) },
                        }),
                    });

                case ConfigurationPath:
                    if (_configurationFailure is not null)
                    {
                        throw new HttpRequestException(_configurationFailure);
                    }

                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new { ShellConfig = new { } }),
                    });

                default:
                    JobHeaders.Add(request.Headers.Authorization?.ToString());
                    return _responses.Dequeue()(cancellationToken);
            }
        }

        private void ReturnJson(HttpStatusCode status, object body)
        {
            _responses.Enqueue(_ => Task.FromResult(JsonResponse(status, body)));
        }

        private static HttpResponseMessage JsonResponse(HttpStatusCode status, object body)
        {
            return new HttpResponseMessage(status) { Content = JsonContent.Create(body) };
        }

        private async Task<HttpResponseMessage> WaitForCancellationAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                throw new InvalidOperationException();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                CancellationObserved = true;
                throw;
            }
        }
    }
}
