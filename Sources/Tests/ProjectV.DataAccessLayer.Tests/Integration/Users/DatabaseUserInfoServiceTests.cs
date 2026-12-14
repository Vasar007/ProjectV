using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.DataAccessLayer.Services.Users;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Persistence;
using ProjectV.DataAccessLayer.Tests.Integration.Infrastructure;
using ProjectV.Models.Users;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Users
{
    [Collection(nameof(PostgresCollection))]
    [Trait("Category", "Integration")]
    [Trait("RequiresDocker", "true")]
    public sealed class DatabaseUserInfoServiceTests : DatabaseTestBase
    {
        private const string Name = "read_er";

        private readonly DatabaseUserInfoService _users;

        public DatabaseUserInfoServiceTests(PostgresFixture fixture)
            : base(fixture)
        {
            _users = new DatabaseUserInfoService(Context, new DataAccessLayerMapper());
        }

        [Fact]
        public async Task AddAsync_PersistsTheUserFields()
        {
            // Arrange.
            var user = CreateUser(Name);

            // Act.
            int written = await _users.AddAsync(user);
            Context.ChangeTracker.Clear();
            var stored = await _users.FindByIdAsync(user.Id);

            // Assert.
            written.Should().Be(1);
            stored.Should().NotBeNull();
            using var scope = new AssertionScope();
            stored!.Id.Should().Be(user.Id);
            stored.UserName.Value.Should().Be(user.UserName.Value);
            stored.Password.Should().Be(user.Password);
            stored.PasswordSalt.Should().Be(user.PasswordSalt);
            stored.CreationTimeUtc.Should().Be(user.CreationTimeUtc);
            stored.Active.Should().Be(user.Active);
        }

        [Theory]
        [InlineData(Name)]
        [InlineData("read%er")]
        [InlineData("read!er")]
        public async Task FindByUserNameAsync_IgnoresCaseAndTreatsPatternCharactersLiterally(string storedName)
        {
            // Arrange.
            var user = CreateUser(storedName);
            await _users.AddAsync(CreateUser("readXer"));
            await _users.AddAsync(user);
            Context.ChangeTracker.Clear();
            var query = UserName.Wrap(storedName.ToUpperInvariant());

            // Act.
            var match = await _users.FindByUserNameAsync(query);

            // Assert.
            match.Should().NotBeNull();
            using var scope = new AssertionScope();
            match!.Id.Should().Be(user.Id);
            match.UserName.Value.Should().Be(storedName);
        }

        [Fact]
        public async Task FindByUserNameAsync_MatchesTheOriginalNonLatinName()
        {
            // Arrange.
            var user = CreateUser("читатель");
            await _users.AddAsync(user);
            Context.ChangeTracker.Clear();

            // Act.
            var match = await _users.FindByUserNameAsync(user.UserName);

            // Assert.
            (match?.Id).Should().Be(user.Id);
        }

        [Fact]
        public async Task FindByUserNameAsync_UnknownName_ReturnsNull()
        {
            // Arrange.
            await _users.AddAsync(CreateUser(Name));
            Context.ChangeTracker.Clear();
            var missing = UserName.Wrap("read%");

            // Act.
            var match = await _users.FindByUserNameAsync(missing);

            // Assert.
            match.Should().BeNull();
        }

        #region Helper Methods

        private static UserInfo CreateUser(string name)
        {
            return RecordGenerator.Instance.CreateUser(name);
        }

        #endregion
    }
}
