using System;
using ProjectV.Models.Authorization;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Internal.Jobs;
using ProjectV.Models.Users;

namespace ProjectV.DataAccessLayer.Tests.Helpers.Generators.Persistence
{
    internal sealed class RecordGenerator
    {
        public static RecordGenerator Instance { get; } = new();

        private RecordGenerator()
        {
        }

        public JobInfo CreateJob(JobId id, string name, int state, int result, string config)
        {
            return new JobInfo(id, name, state, result, config);
        }

        public UserInfo CreateUser(string name)
        {
            return new UserInfo(
                UserId.Create(), UserName.Wrap(name), Password.Wrap("user hash"), "user salt",
                GetTimestamp(), active: true, refreshToken: null
            );
        }

        public RefreshTokenInfo CreateToken(UserId owner)
        {
            var created = GetTimestamp();
            return new RefreshTokenInfo(
                RefreshTokenId.Create(), owner, Password.Wrap("token hash"), "token salt",
                created, created.AddDays(1)
            );
        }

        private static DateTime GetTimestamp()
        {
            // PostgreSQL rounds timestamps to microseconds. Use whole seconds for exact comparisons.
            return DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()).UtcDateTime;
        }
    }
}
