using System;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.EntityFrameworkCore;
using ProjectV.DataAccessLayer.Services.Tokens.Models;
using ProjectV.DataAccessLayer.Services.Users.Models;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Users;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests
{
    [Trait("Category", "Unit")]
    public sealed class ProjectVDbContextTests
    {
        public ProjectVDbContextTests()
        {
        }

        #region Change Tracking Tests

        [Fact]
        public void Add_UserWithRefreshToken_TracksOnlyTheUser()
        {
            // Arrange.
            using var context = CreateContext();
            var userId = Guid.NewGuid();
            var token = CreateToken(userId);
            var user = CreateUser(userId, token);

            // Act.
            context.GetUserDbSet().Add(user);

            // Assert.
            using var scope = new AssertionScope();
            context.Entry(user).State.Should().Be(EntityState.Added);
            context.Entry(token).State.Should().Be(EntityState.Detached);
            user.RefreshToken.Should().BeSameAs(token);
        }

        [Fact]
        public void Add_SeparateToken_PreservesTheOwnerAndTokenIds()
        {
            // Arrange.
            using var context = CreateContext();
            var userId = Guid.NewGuid();
            var token = CreateToken(userId);

            // Act.
            context.GetTokenDbSet().Add(token);

            // Assert.
            using var scope = new AssertionScope();
            context.Entry(token).State.Should().Be(EntityState.Added);
            token.WrappedUserId.Value.Should().Be(userId);
            token.WrappedId.Value.Should().Be(UserDataGenerator.TokenId);
        }

        #endregion

        #region Helper Methods

        private static ProjectVDbContext CreateContext()
        {
            // EF builds the Npgsql model without opening a connection.
            return new ProjectVDbContext(new DatabaseOptions("Host=localhost", canUseDatabase: true));
        }

        private static RefreshTokenDbInfo CreateToken(Guid userId)
        {
            return UserDataGenerator.Instance.CreateToken(userId);
        }

        private static UserDbInfo CreateUser(Guid userId, RefreshTokenDbInfo token)
        {
            return UserDataGenerator.Instance.CreateUser(userId, token);
        }

        #endregion
    }
}
