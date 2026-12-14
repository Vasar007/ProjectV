using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.DataAccessLayer.Services.Jobs;
using ProjectV.DataAccessLayer.Tests.Helpers.Generators.Persistence;
using ProjectV.DataAccessLayer.Tests.Integration.Infrastructure;
using ProjectV.Models.Internal.Jobs;
using Xunit;

namespace ProjectV.DataAccessLayer.Tests.Integration.Jobs
{
    [Collection(nameof(PostgresCollection))]
    [Trait("Category", "Integration")]
    [Trait("RequiresDocker", "true")]
    public sealed class DatabaseJobInfoServiceTests : DatabaseTestBase
    {
        private readonly DatabaseJobInfoService _jobs;

        public DatabaseJobInfoServiceTests(PostgresFixture fixture)
            : base(fixture)
        {
            _jobs = new DatabaseJobInfoService(Context, new DataAccessLayerMapper());
        }

        [Fact]
        public async Task AddAsync_PersistsTheJobAndItsConfiguration()
        {
            // Arrange.
            var job = CreateJob();

            // Act.
            int written = await _jobs.AddAsync(job);
            Context.ChangeTracker.Clear();
            var stored = await _jobs.FindByIdAsync(job.Id);

            // Assert.
            written.Should().Be(1);
            AssertJob(stored, job);
        }

        [Fact]
        public async Task UpdateAsync_ChangesOnlyTheSelectedJob()
        {
            // Arrange.
            var original = CreateJob();
            var other = CreateJob();
            var replacement = CreateReplacement(original.Id);
            await _jobs.AddAsync(original);
            await _jobs.AddAsync(other);
            Context.ChangeTracker.Clear();

            // Act.
            int written = await _jobs.UpdateAsync(replacement);
            Context.ChangeTracker.Clear();

            // Assert.
            written.Should().Be(1);
            AssertJob(await _jobs.FindByIdAsync(original.Id), replacement);
            AssertJob(await _jobs.FindByIdAsync(other.Id), other);
        }

        [Fact]
        public async Task FindByIdAsync_UnknownId_ReturnsNull()
        {
            // Arrange.
            await _jobs.AddAsync(CreateJob());
            Context.ChangeTracker.Clear();

            // Act.
            var missing = await _jobs.FindByIdAsync(JobId.Create());

            // Assert.
            missing.Should().BeNull();
        }

        #region Helper Methods

        private static JobInfo CreateJob()
        {
            return RecordGenerator.Instance.CreateJob(JobId.Create(), "first pass", 2, 5, "<input />");
        }

        private static JobInfo CreateReplacement(JobId id)
        {
            return RecordGenerator.Instance.CreateJob(id, "second pass", 7, 11, "<output />");
        }

        private static void AssertJob(JobInfo? actual, JobInfo expected)
        {
            actual.Should().NotBeNull();
            using var scope = new AssertionScope();
            actual!.Id.Should().Be(expected.Id);
            actual.Name.Should().Be(expected.Name);
            actual.State.Should().Be(expected.State);
            actual.Result.Should().Be(expected.Result);
            actual.Config.Should().Be(expected.Config);
        }

        #endregion
    }
}
