using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.DataAccessLayer.Services.Tokens;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Persistence;
using ProjectV.DataAccessLayer.Tests.Integration.Infrastructure;
using ProjectV.Models.Authorization.Tokens;
using ProjectV.Models.Users;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Tokens
{
    [Collection(nameof(PostgresCollection))]
    [Trait("Category", "Integration")]
    [Trait("RequiresDocker", "true")]
    public sealed class DatabaseRefreshTokenInfoServiceTests : DatabaseTestBase
    {
        private readonly DatabaseRefreshTokenInfoService _tokens;
        private readonly DateTimeOffset _createdAt = DateTimeOffset.UtcNow;

        public DatabaseRefreshTokenInfoServiceTests(PostgresFixture fixture)
            : base(fixture)
        {
            _tokens = new DatabaseRefreshTokenInfoService(Context, new DataAccessLayerMapper());
        }

        [Fact]
        public async Task AddAsync_PersistsTheOwnerAndExpiry()
        {
            // Arrange.
            var token = CreateToken(TimeSpan.FromHours(37));

            // Act.
            int written = await _tokens.AddAsync(token);
            Context.ChangeTracker.Clear();
            var stored = await _tokens.FindByIdAsync(token.Id);

            // Assert.
            written.Should().Be(1);
            AssertToken(stored, token);
        }

        [Fact]
        public async Task FindByUserIdAsync_MultipleOwners_ReturnsEachOwnersToken()
        {
            // Arrange.
            var first = CreateToken(TimeSpan.FromDays(7));
            var second = CreateToken(TimeSpan.FromDays(14));
            await _tokens.AddAsync(first);
            await _tokens.AddAsync(second);
            Context.ChangeTracker.Clear();

            // Act.
            var secondMatch = await _tokens.FindByUserIdAsync(second.UserId);
            var firstMatch = await _tokens.FindByUserIdAsync(first.UserId);

            // Assert.
            AssertToken(secondMatch, second);
            AssertToken(firstMatch, first);
        }

        [Fact]
        public async Task FindByUserIdAsync_UnknownOwner_ReturnsNull()
        {
            // Arrange.
            await _tokens.AddAsync(CreateToken(TimeSpan.FromDays(1)));
            Context.ChangeTracker.Clear();

            // Act.
            var match = await _tokens.FindByUserIdAsync(UserId.Create());

            // Assert.
            match.Should().BeNull();
        }

        #region Helper Methods

        private RefreshTokenInfo CreateToken(TimeSpan lifetime)
        {
            return RecordGenerator.Instance.CreateToken(UserId.Create(), _createdAt, lifetime);
        }

        private static void AssertToken(RefreshTokenInfo? actual, RefreshTokenInfo expected)
        {
            actual.Should().NotBeNull();
            using var scope = new AssertionScope();
            actual!.Id.Should().Be(expected.Id);
            actual.UserId.Should().Be(expected.UserId);
            actual.TokenHash.Should().Be(expected.TokenHash);
            actual.TokenSalt.Should().Be(expected.TokenSalt);
            actual.CreationTimeUtc.Should().Be(expected.CreationTimeUtc);
            actual.ExpiryDateUtc.Should().Be(expected.ExpiryDateUtc);
        }

        #endregion
    }
}
