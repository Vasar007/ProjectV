using System;
using System.Net;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json.Linq;
using ProjectV.Configuration.Options;
using ProjectV.Core.Services.Clients;
using ProjectV.Core.Tests.Helpers.Stubs.Http;
using ProjectV.Models.WebServices.Requests;

namespace ProjectV.Core.Tests.Helpers.Http
{
    internal sealed class CommunicationClientFixture : IDisposable
    {
        public const string UserName = "reader";
        public const string Password = "sample";

        private CommunicationServiceClient? _client;

        public StubHttpMessageHandler Requests { get; }
        public StubHttpClientFactory Factory { get; }
        public ProjectVServiceOptions Options { get; } = CreateServiceOptions();
        public UserServiceOptions User { get; } = new();
        public LoginRequest Login { get; } = new() { UserName = UserName, Password = Password };

        public CommunicationServiceClient Client =>
            _client ??= CreateClientWithAllArguments(Factory, Options, User);

        public CommunicationClientFixture(
            HttpStatusCode status = HttpStatusCode.OK,
            string body = "{}",
            string mediaType = "application/json"
        )
        {
            Requests = new StubHttpMessageHandler(_ => new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType),
            });
            Factory = new StubHttpClientFactory(Requests);
        }

        public void Dispose()
        {
            _client?.Dispose();
            Requests.Dispose();
        }

        public static string Tokens(string access, DateTime accessExpiry, string refresh, DateTime refreshExpiry)
        {
            return new JObject
            {
                ["AccessToken"] = new JObject { ["Token"] = access, ["ExpiryDateUtc"] = accessExpiry },
                ["RefreshToken"] = new JObject { ["Token"] = refresh, ["ExpiryDateUtc"] = refreshExpiry },
            }.ToString();
        }

        public static string ServiceError(string code, string message)
        {
            return new JObject { ["ErrorCode"] = code, ["ErrorMessage"] = message }.ToString();
        }

        public static CommunicationServiceClient CreateClientWithAllArguments(
            IHttpClientFactory factory,
            ProjectVServiceOptions options,
            UserServiceOptions user
        )
        {
            return new CommunicationServiceClient(factory, options, user);
        }

        private static ProjectVServiceOptions CreateServiceOptions()
        {
            return new ProjectVServiceOptions
            {
                RestApi = new RestApiOptions
                {
                    CommunicationServiceBaseAddress = "https://service.test",
                    CommunicationServiceLoginApiUrl = "/api/v1/Users/Login",
                },
                HttpClient = new HttpClientOptions
                {
                    HttpClientDefaultName = "login-client",
                    ShouldDisposeHttpClient = true,
                },
            };
        }
    }
}
