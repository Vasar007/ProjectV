using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Helpers.Stubs.Authentication;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.Models.WebServices.Responses;
using ProjectV.Tests.Web;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Authentication
{
    public sealed class ParallelSignupTests : ScenarioBaseTest
    {
        public ParallelSignupTests()
        {
        }

        protected override WebApplicationFactory<Startup> CreateFactory()
        {
            return new TestWebApplicationFactory<Startup>
            {
                Settings = { ["UserServiceOptions:AllowSignup"] = "true" },
                ConfigureServices = services =>
                    services.AddSingleton<IPasswordManager>(_ => new StubPasswordManager(signupCount: 2)),
            };
        }

        [Fact]
        public async Task Signup_TwoRequestsForOneName_CreatesOneUserThatCanSignIn()
        {
            // Arrange.
            var firstSignup = CommunicationApi.SignupAsync(Client, AccountName, AccountPassword);
            var secondSignup = CommunicationApi.SignupAsync(Client, AccountName, AccountPassword);

            // Act.
            var responses = await Task.WhenAll(firstSignup, secondSignup);

            // Assert.
            using var created = responses.MinBy(response => response.StatusCode)!;
            using var rejected = responses.MaxBy(response => response.StatusCode)!;
            created.StatusCode.Should().Be(HttpStatusCode.OK);
            rejected.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            var error = await rejected.Content.ReadFromJsonAsync<SignupResponse>();
            (error?.ErrorCode).Should().Be(ResponseErrorCodes.UserNameTaken);
            await SignInAsync();
        }
    }
}
