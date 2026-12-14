using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Controllers
{
    public sealed class UsersControllerTests : WebApiBaseTest
    {
        public UsersControllerTests()
        {
        }

        [Fact]
        public async Task Signup_Disabled_ReturnsThePolicyError()
        {
            // Arrange.
            const string userName = "new-user";
            const string password = "test-password";

            // Act.
            using var response = await CommunicationApi.SignupAsync(Client, userName, password);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            var result = await response.Content.ReadFromJsonAsync<SignupResponse>();
            result.Should().NotBeNull();
            using var scope = new AssertionScope();
            result!.Success.Should().BeFalse();
            result.ErrorCode.Should().Be("S02");
        }
    }
}
