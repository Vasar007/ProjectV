using System.Threading.Tasks;
using Testcontainers.PostgreSql;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Infrastructure
{
    public sealed class PostgresFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _database;

        public PostgresFixture()
        {
            _database = new PostgreSqlBuilder("postgres:19.0-alpine").Build();
        }

        public async Task InitializeAsync()
        {
            try
            {
                await _database.StartAsync();
                await using var context = CreateContext();
                await context.Database.EnsureCreatedAsync();
            }
            catch
            {
                await _database.DisposeAsync();
                throw;
            }
        }

        public ProjectVDbContext CreateContext()
        {
            var options = new DatabaseOptions(_database.GetConnectionString(), canUseDatabase: true);
            return new ProjectVDbContext(options);
        }

        public async Task DisposeAsync()
        {
            await _database.DisposeAsync();
        }
    }
}
