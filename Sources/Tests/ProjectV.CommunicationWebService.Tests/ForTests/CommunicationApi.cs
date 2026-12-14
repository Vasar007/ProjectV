using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace ProjectV.CommunicationWebService.Tests.ForTests
{
    internal static class CommunicationApi
    {
        public const string RequestsPath = "/api/v1/Requests";
        public const string BearerScheme = "Bearer";

        public static Task<HttpResponseMessage> SignupAsync(HttpClient client, string userName, string password)
        {
            var registration = new
            {
                UserName = userName,
                Password = password,
                ConfirmPassword = password,
                Timestamp = DateTime.UtcNow
            };
            return client.PostAsJsonAsync("/api/v1/Users/signup", registration);
        }

        public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string userName, string password)
        {
            return client.PostAsJsonAsync("/api/v1/Users/login", new { UserName = userName, Password = password });
        }
    }
}
