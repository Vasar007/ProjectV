using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Infrastructure
{
    public abstract class DatabaseTestBase : IAsyncLifetime
    {
        private IDbContextTransaction? _transaction;

        protected ProjectVDbContext Context { get; }

        protected DataAccessLayerMapper Mapper { get; } = new DataAccessLayerMapper();

        protected DatabaseTestBase(PostgresFixture fixture)
        {
            Context = fixture.CreateContext();
        }

        public async Task InitializeAsync()
        {
            _transaction = await Context.Database.BeginTransactionAsync();
        }

        public async Task DisposeAsync()
        {
            try
            {
                // No test commits. Disposing the transaction rolls back its writes.
                if (_transaction is not null)
                {
                    await _transaction.DisposeAsync();
                }
            }
            finally
            {
                await Context.DisposeAsync();
            }
        }
    }
}
