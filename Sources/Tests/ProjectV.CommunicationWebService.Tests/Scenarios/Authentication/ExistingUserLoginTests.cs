using System;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.CommunicationWebService.Tests.ForTests;
using ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization;
using ProjectV.Models.Users;
using ProjectV.Models.WebServices.Responses;
using Xunit;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Authentication
{
    public sealed class ExistingUserLoginTests : ScenarioBaseTest
    {
        public ExistingUserLoginTests()
            : base(allowSignup: false)
        {
        }

        [Fact]
        public async Task Login_SignupDisabled_GrantsAccessToAnExistingUser()
        {
            // Arrange.
            const string newUser = "another-user";
            await AddExistingUserAsync();

            // Act.
            using var signup = await CommunicationApi.SignupAsync(Client, newUser, AccountPassword);
            using var login = await LoginAsync(AccountPassword);

            // Assert.
            signup.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
            var rejection = await signup.Content.ReadFromJsonAsync<SignupResponse>();
            (rejection?.ErrorCode).Should().Be(ResponseErrorCodes.SignupDisabled);
            login.StatusCode.Should().Be(HttpStatusCode.OK);
            var tokens = await login.Content.ReadFromJsonAsync<TokenResponse>();
            string? token = tokens?.AccessToken?.Token;
            token.Should().NotBeNullOrWhiteSpace();

            // Act.
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                CommunicationApi.BearerScheme,
                token
            );
            using var response = await Client.GetAsync(CommunicationApi.RequestsPath);

            // Assert.
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        #region Helper Methods

        private async Task AddExistingUserAsync()
        {
            var passwords = Factory.Services.GetRequiredService<IPasswordManager>();
            var users = Factory.Services.GetRequiredService<IUserInfoService>();
            byte[] salt = passwords.GetSecureSalt();
            var user = new UserInfo(
                UserId.Create(),
                UserName.Wrap(AccountName),
                passwords.HashUsingPbkdf2(Password.Wrap(AccountPassword), salt),
                Convert.ToBase64String(salt),
                DateTime.UtcNow,
                active: true,
                refreshToken: null
            );
            int added = await users.AddAsync(user);
            added.Should().Be(1);
        }

        #endregion
    }
}
