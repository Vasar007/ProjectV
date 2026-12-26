using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Internal.Jobs;
using Xunit;

namespace ProjectV.Models.Tests.Internal
{
    [Trait("Category", "Unit")]
    public sealed class JobInfoTests
    {
        public JobInfoTests()
        {
        }

        [Fact]
        public void ToLogString_ConfigWithAProviderKey_DescribesTheJobWithoutTheKey()
        {
            // Arrange.
            const string name = "Nightly job";
            const string key = "synthetic-key";
            var job = CreateJob(name, $"<TmdbCrawler TmdbApiKey=\"{key}\" />");

            // Act.
            string text = job.ToLogString();

            // Assert.
            using var scope = new AssertionScope();
            text.Should().Contain($"Id: {job.Id}").And.Contain($"Name: {name}");
            text.Should().NotContain(key);
        }

        #region Helper Methods

        private static JobInfo CreateJob(string name, string config)
        {
            return JobInfo.Create(name, config);
        }

        #endregion
    }
}
