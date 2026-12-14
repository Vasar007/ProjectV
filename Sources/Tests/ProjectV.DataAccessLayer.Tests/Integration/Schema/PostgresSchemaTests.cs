using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using ProjectV.DataAccessLayer.Tests.Integration.Infrastructure;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Schema
{
    [Collection(nameof(PostgresCollection))]
    [Trait("Category", "Integration")]
    [Trait("RequiresDocker", "true")]
    public sealed class PostgresSchemaTests : DatabaseTestBase
    {
        public PostgresSchemaTests(PostgresFixture fixture)
            : base(fixture)
        {
        }

        [Fact]
        public async Task Schema_ExposesTheExpectedTablesAndOwnerColumns()
        {
            // Arrange.
            const string query =
                "SELECT table_name || '.' || column_name || ':' || data_type AS \"Value\" " +
                "FROM information_schema.columns WHERE table_schema = 'public'";

            // Act.
            var columns = await Context.Database.SqlQueryRaw<string>(query).ToListAsync();

            // Assert.
            columns.Should().Contain(new[]
            {
                "jobs.id:uuid",
                "users.id:uuid",
                "users.user_name:text",
                "tokens.id:uuid",
                "tokens.user_name:uuid",
                "tokens.expiry_date:timestamp with time zone",
            });
        }
    }
}
