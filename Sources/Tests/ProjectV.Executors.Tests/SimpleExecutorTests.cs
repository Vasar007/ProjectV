using System;
using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Internal.Jobs;
using Xunit;

namespace ProjectV.Executors.Tests
{
    [Trait("Category", "Unit")]
    public sealed class SimpleExecutorTests
    {
        public SimpleExecutorTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_PreservesTheJobIdAndExecutionSchedule()
        {
            // Arrange.
            const int executionsNumber = 3;
            var job = CreateJob();
            var delay = TimeSpan.FromSeconds(5);

            // Act.
            var executor = CreateExecutorWithAllArguments(job, executionsNumber, delay);

            // Assert.
            using var scope = new AssertionScope();
            executor.Id.Should().Be(job.Id);
            executor.ExecutionsNumber.Should().Be(executionsNumber);
            executor.DelayTime.Should().Be(delay);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_RejectsNonPositiveExecutionCounts(int count)
        {
            // Arrange.
            var job = CreateJob();

            // Act.
            Action create = () => CreateExecutorWithAllArguments(job, count, TimeSpan.Zero);

            // Assert.
            var error = create.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("executionsNumber");
            error.Which.ActualValue.Should().Be(count);
        }

        [Fact]
        public void Constructor_RejectsNullJobs()
        {
            // Arrange.
            var actions = new List<Action>
            {
                () => CreateExecutorWithAllArguments(jobInfo: null!, executionsNumber: 1, delayTime: TimeSpan.Zero),
            };

            // Act. / Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("jobInfo");
            }
        }

        #endregion

        #region Helper Methods

        private static SimpleExecutor CreateExecutorWithAllArguments(
            JobInfo jobInfo,
            int executionsNumber,
            TimeSpan delayTime
        )
        {
            return new SimpleExecutor(jobInfo, executionsNumber, delayTime);
        }

        private static JobInfo CreateJob()
        {
            var id = JobId.Wrap(Guid.Parse("71ebaac3-ff81-42b9-af2f-ef1112c53241"));
            return new JobInfo(id, "Ratings", state: 0, result: 0, config: "<job />");
        }

        #endregion
    }
}
