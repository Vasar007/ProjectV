using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Http
{
    internal sealed class StubJobHandler : HttpMessageHandler
    {
        public const string LoginPath = "/login";
        public const string ConfigurationPath = "/configuration";
        public const string ProcessingPath = "/processing";
        public const string FirstToken = "first-access";
        public const string NewToken = "new-access";

        public int Logins { get; private set; }
        public int ConfigurationRequests { get; private set; }
        public List<string?> JobHeaders { get; } = [];
        public List<string> JobPaths { get; } = [];
        public Func<Task<HttpResponseMessage>>? LoginAgainAsync { get; set; }
        public Func<Task<HttpResponseMessage>>? ConfigureAsync { get; set; }
        public Func<CancellationToken, Task<HttpResponseMessage>> RespondAsync { get; set; } = null!;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            if (request.Method != HttpMethod.Post)
            {
                throw new InvalidOperationException("Expected a POST request.");
            }

            string path = request.RequestUri!.AbsolutePath;
            switch (path)
            {
                case LoginPath:
                    ++Logins;
                    if (Logins > 1 && LoginAgainAsync is not null)
                    {
                        return LoginAgainAsync();
                    }

                    var now = DateTime.UtcNow;
                    string token = Logins == 1 ? FirstToken : NewToken;
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new
                        {
                            AccessToken = new { Token = token, ExpiryDateUtc = now.AddHours(1) },
                            RefreshToken = new { Token = "refresh", ExpiryDateUtc = now.AddDays(1) },
                        }),
                    });

                case ConfigurationPath:
                    ++ConfigurationRequests;
                    if (ConfigureAsync is not null)
                    {
                        return ConfigureAsync();
                    }

                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = JsonContent.Create(new { ShellConfig = new { } }),
                    });

                default:
                    JobPaths.Add(path);
                    JobHeaders.Add(request.Headers.Authorization?.ToString());
                    return RespondAsync(cancellationToken);
            }
        }
    }
}
