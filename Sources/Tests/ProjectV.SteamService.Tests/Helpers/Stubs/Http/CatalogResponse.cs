using System;
using System.Net;

namespace ProjectV.SteamService.Tests.Helpers.Stubs.Http
{
    internal sealed record CatalogResponse
    {
        public const string ApiKey = "0123456789abcdef0123456789abcdef";
        public const string KeyHeader = "x-webapi-key";

        public static CatalogResponse FirstPage { get; } = Page(
            "{\"response\":{\"apps\":[{\"appid\":10,\"name\":\"First\"},{\"appid\":20,\"name\":\"Shared\"}]," +
            "\"have_more_results\":true,\"last_appid\":20}}"
        );

        public static CatalogResponse MiddlePage { get; } = Page(
            "{\"response\":{\"apps\":[{\"appid\":30,\"name\":\"Middle\"},{\"appid\":40,\"name\":\"Shared\"}]," +
            "\"have_more_results\":true,\"last_appid\":40}}"
        );

        public static CatalogResponse FinalPage { get; } = Page(
            "{\"response\":{\"apps\":[{\"appid\":730,\"name\":\"Synthetic Game Alpha\"}],\"have_more_results\":false}}"
        );

        public static CatalogResponse CancelRequest { get; } = new() { Cancel = true };

        public string? Body { get; private init; }
        public bool Cancel { get; private init; }
        public HttpStatusCode Status { get; private init; } = HttpStatusCode.OK;
        public Uri? Location { get; private init; }

        private CatalogResponse()
        {
        }

        public static CatalogResponse Page(string body)
        {
            return new CatalogResponse { Body = body };
        }

        public static CatalogResponse FailureWithKey(HttpStatusCode status)
        {
            return new CatalogResponse { Status = status, Body = ApiKey };
        }

        public static CatalogResponse Redirect(string location)
        {
            return new CatalogResponse { Status = HttpStatusCode.Redirect, Location = new Uri(location) };
        }
    }
}
