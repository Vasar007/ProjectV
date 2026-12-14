using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Infrastructure
{
    [CollectionDefinition(nameof(PostgresCollection))]
    public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
        public PostgresCollection()
        {
        }
    }
}
