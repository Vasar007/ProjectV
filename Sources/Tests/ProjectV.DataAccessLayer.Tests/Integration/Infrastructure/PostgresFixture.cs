using System.Threading.Tasks;
using ProjectV.DataAccessLayer.Tests.Helpers;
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
            return DatabaseContextFactory.Create(_database.GetConnectionString());
        }

        public async Task DisposeAsync()
        {
            await _database.DisposeAsync();
        }
    }
}
