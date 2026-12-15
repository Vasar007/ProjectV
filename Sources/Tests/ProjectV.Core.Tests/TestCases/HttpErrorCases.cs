using System.Collections.Generic;
using System.Net;
using ProjectV.Tests.Cases;

namespace ProjectV.Core.Tests.TestCases
{
    public sealed record HttpError(HttpStatusCode Status, string MediaType, string Body, string ExpectedMessage);

    internal sealed class HttpErrorCases : TestCaseSource<HttpError>
    {
        public HttpErrorCases()
        {
        }

        protected override IEnumerable<HttpError> GetCases()
        {
            yield return new HttpError(HttpStatusCode.BadGateway, "text/html", "<html>private</html>", "Bad Gateway");
            yield return new HttpError(HttpStatusCode.Unauthorized, "text/plain", "private", "Unauthorized");
            yield return new HttpError(HttpStatusCode.BadRequest, "application/json", "{", "Bad Request");
            yield return new HttpError(HttpStatusCode.BadRequest, "application/json", "{}", "Bad Request");
            const string title = "One or more validation errors occurred.";
            yield return new HttpError(
                HttpStatusCode.BadRequest,
                "application/problem+json",
                $$$"""{"title":"{{{title}}}","status":400,"errors":{"Password":["Required."]}}""",
                title
            );
        }
    }
}
