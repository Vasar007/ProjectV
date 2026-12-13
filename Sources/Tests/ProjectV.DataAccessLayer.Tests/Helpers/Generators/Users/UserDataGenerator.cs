using System;
using ProjectV.DataAccessLayer.Services.Tokens.Models;
using ProjectV.DataAccessLayer.Services.Users.Models;

namespace ProjectV.DataAccessLayer.Tests.Helpers.Generators.Users
{
    internal sealed class UserDataGenerator
    {
        public const string UserName = "reader";
        public const string PasswordHash = "user hash";
        public const string PasswordSalt = "user salt";

        public static UserDataGenerator Instance { get; } = new();

        public static Guid TokenId { get; } = new("65ce21c1-3a5a-4f4f-94cb-652dd49ccc32");

        private static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private UserDataGenerator()
        {
        }

        public RefreshTokenDbInfo CreateToken(Guid userId)
        {
            return new RefreshTokenDbInfo(
                TokenId, userId, "token hash", "token salt", CreatedAt, CreatedAt.AddDays(1)
            );
        }

        public UserDbInfo CreateUser(
            Guid userId,
            RefreshTokenDbInfo? token,
            string userName = UserName,
            string password = PasswordHash,
            string passwordSalt = PasswordSalt)
        {
            return new UserDbInfo(
                userId, userName, password, passwordSalt, CreatedAt, active: true, refreshToken: token
            );
        }
    }
}
