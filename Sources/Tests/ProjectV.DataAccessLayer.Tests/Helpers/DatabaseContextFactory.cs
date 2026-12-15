namespace ProjectV.DataAccessLayer.Tests.Helpers
{
    internal static class DatabaseContextFactory
    {
        public static ProjectVDbContext Create(string connectionString)
        {
            return new ProjectVDbContext(new DatabaseOptions(connectionString, canUseDatabase: true));
        }

        public static ProjectVDbContext CreateForTracking()
        {
            // EF builds the Npgsql model without opening a connection.
            return Create("Host=localhost");
        }
    }
}
