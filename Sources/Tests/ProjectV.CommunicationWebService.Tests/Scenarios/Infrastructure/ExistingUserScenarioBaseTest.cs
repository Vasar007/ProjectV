using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using ProjectV.CommonWebApi.Authorization.Passwords;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.Models.Authorization;
using ProjectV.Models.Users;

namespace ProjectV.CommunicationWebService.Tests.Scenarios.Infrastructure
{
    public abstract class ExistingUserScenarioBaseTest : ScenarioBaseTest
    {
        protected ExistingUserScenarioBaseTest()
            : base(allowSignup: false)
        {
        }

        protected async Task AddExistingUserAsync()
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
    }
}
