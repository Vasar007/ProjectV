using System.Net;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.CommunicationWebService.Tests.ForTests;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Controllers
{
    public sealed class RequestsControllerTests : WebApiBaseTest
    {
        public RequestsControllerTests()
        {
        }

        [Fact]
        public async Task Requests_WithoutToken_RejectsBothMethodsBeforeReadingTheBody()
        {
            // Arrange.
            using var content = CreateMalformedJson();

            // Act.
            using var get = await Client.GetAsync(CommunicationApi.RequestsPath);
            using var post = await Client.PostAsync(CommunicationApi.RequestsPath, content);

            // Assert.
            using var scope = new AssertionScope();
            get.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            post.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            post.Headers.WwwAuthenticate.Should().Contain(challenge => challenge.Scheme == CommunicationApi.BearerScheme);
        }
    }
}
