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
                UserId.Create(),
                UserName.Wrap(name),
                Password.Wrap("user hash"),
                "user salt",
                GetTimestamp(DateTimeOffset.UtcNow),
                active: true,
                refreshToken: null
            );
        }

        public RefreshTokenInfo CreateToken(UserId owner, DateTimeOffset createdAt, TimeSpan lifetime)
        {
            var created = GetTimestamp(createdAt);
            return new RefreshTokenInfo(
                RefreshTokenId.Create(),
                owner,
                Password.Wrap("token hash"),
                "token salt",
                created,
                created.Add(lifetime)
            );
        }

        private static DateTime GetTimestamp(DateTimeOffset instant)
        {
            // PostgreSQL rounds timestamps to microseconds. Use whole seconds for exact comparisons.
            return DateTimeOffset.FromUnixTimeSeconds(instant.ToUnixTimeSeconds()).UtcDateTime;
        }
    }
}
