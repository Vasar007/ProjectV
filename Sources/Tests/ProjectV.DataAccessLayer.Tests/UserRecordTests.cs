using System;
using AwesomeAssertions;
using ProjectV.DataAccessLayer.Services.Tokens.Models;
using ProjectV.DataAccessLayer.Services.Users.Models;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Users;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests
{
    [Trait("Category", "Unit")]
    public sealed class UserRecordTests
    {
        private const string Blank = " ";

        public UserRecordTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_TokenWithoutAnOwner_RejectsTheEmptyUserId()
        {
            // Arrange.
            Guid userId = Guid.Empty;

            // Act.
            Action create = () => CreateToken(userId);

            // Assert.
            create.Should().Throw<ArgumentException>().WithParameterName(nameof(userId));
        }

        [Theory]
        [InlineData(Blank, UserDataGenerator.PasswordHash, UserDataGenerator.PasswordSalt, "userName")]
        [InlineData(UserDataGenerator.UserName, Blank, UserDataGenerator.PasswordSalt, "password")]
        [InlineData(UserDataGenerator.UserName, UserDataGenerator.PasswordHash, Blank, "passwordSalt")]
        public void Constructor_BlankUserField_ReportsTheOffendingParameter(
            string userName,
            string password,
            string passwordSalt,
            string parameter)
        {
            // Arrange.
            var userId = Guid.NewGuid();

            // Act.
            Action create = () => CreateUser(userId, userName, password, passwordSalt);

            // Assert.
            create.Should().Throw<ArgumentException>().WithParameterName(parameter);
        }

        #endregion

        #region Helper Methods

        private static RefreshTokenDbInfo CreateToken(Guid userId)
        {
            return UserDataGenerator.Instance.CreateToken(userId);
        }

        private static UserDbInfo CreateUser(Guid userId, string userName, string password, string passwordSalt)
        {
            return UserDataGenerator.Instance.CreateUser(userId, null, userName, password, passwordSalt);
        }

        #endregion
    }
}
