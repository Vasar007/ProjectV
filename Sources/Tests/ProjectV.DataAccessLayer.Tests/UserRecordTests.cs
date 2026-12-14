using System;
using AwesomeAssertions;
using ProjectV.DataAccessLayer.Services.Tokens.Models;
using ProjectV.DataAccessLayer.Services.Users.Models;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Users;
using ProjectV.DataAccessLayer.Tests.TestCases;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests
{
    [Trait("Category", "Unit")]
    public sealed class UserRecordTests
    {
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
        [ClassData(typeof(BlankUserFieldCases))]
        public void Constructor_BlankUserField_ReportsTheOffendingParameter(TestCase<BlankUserField> testCase)
        {
            // Arrange.
            var input = testCase.Value;
            var userId = Guid.NewGuid();

            // Act.
            var create = () => CreateUser(userId, input.UserName, input.Password, input.PasswordSalt);

            // Assert.
            create.Should().Throw<ArgumentException>().WithParameterName(input.ParameterName);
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
