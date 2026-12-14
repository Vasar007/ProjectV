using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration
{
    [CollectionDefinition(nameof(PostgresCollection))]
    public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
        public PostgresCollection()
        {
        }
    }
}
