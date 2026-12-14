using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.IO.Output;
using ProjectV.IO.Output.WebService;
using ProjectV.Models.Data;
using ProjectV.Models.Internal;
using ProjectV.OutputProcessing.Tests.Helpers.Stubs.Outputters;
using ProjectV.OutputProcessing.Tests.TestCases;
using ProjectV.Tests.Cases;
using Xunit;

namespace ProjectV.OutputProcessing.Tests
{
    [Trait("Category", "Integration")]
    public sealed class OutputManagerTests
    {
        private const string DefaultStorageName = "default";
        private const string StorageName = "films";

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public OutputManagerTests()
        {
        }

        #region Constructor Tests

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Constructor_RejectsBlankDefaultStorage(string name)
        {
            // Arrange.
            Action create = () => CreateManagerWithAllArguments(name);

            // Act & Assert.
            create.Should().ThrowExactly<ArgumentException>().WithParameterName("defaultStorageName");
        }

        [Fact]
        public void Constructor_RejectsNullDefaultStorage()
        {
            // Arrange.
            var actions = new List<Action>
            {
                () => CreateManagerWithAllArguments(defaultStorageName: null!),
            };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("defaultStorageName");
            }
        }

        #endregion

        #region Registration Tests

        [Fact]
        public void Registration_RejectsNullOutputs()
        {
            // Arrange.
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var actions = new List<Action>
            {
                () => manager.Add(item: null!),
                () => manager.Remove(item: null!),
            };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("item");
            }
        }

        [Fact]
        public void Remove_RegisteredOutput_ReturnsTrueOnlyOnTheFirstCall()
        {
            // Arrange.
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var output = new OutputTransmitter();
            manager.Add(output);

            // Act.
            bool removed = manager.Remove(output);
            bool removedAgain = manager.Remove(output);

            // Assert.
            using var scope = new AssertionScope();
            removed.Should().BeTrue();
            removedAgain.Should().BeFalse();
        }

        #endregion

        #region SaveResults Tests

        [Theory]
        [InlineData(StorageName)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task SaveResults_WithOrWithoutAFlowName_SendsSortedGroupsToTheRequestedDestination(
            string flowStorageName
        )
        {
            // Arrange.
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var destination = new OutputTransmitter();
            manager.Add(destination);
            var flow = manager.CreateFlow(flowStorageName);
            var otherId = Guid.Parse("115eb5d4-c041-47d8-a583-9aeb1b820c61");
            var ratings = new[]
            {
                CreateRating(1, 4.5, Guid.Empty),
                CreateRating(2, 8.5, otherId),
                CreateRating(3, 7.5, Guid.Empty),
                CreateRating(4, 3.5, otherId),
            };

            // Act.
            await flow.ProcessAsync(ratings).WaitAsync(Timeout);
            bool saved = await manager.SaveResults(flow, StorageName).WaitAsync(Timeout);

            // Assert.
            var groups = destination.GetResults();
            using var scope = new AssertionScope();
            saved.Should().BeTrue();
            destination.StorageName.Should().Be(StorageName);
            groups.Should().HaveCount(2);
            groups.Single(group => group[0].RatingId == Guid.Empty).Should().Equal(ratings[2], ratings[0]);
            groups.Single(group => group[0].RatingId == otherId).Should().Equal(ratings[1], ratings[3]);
        }

        [Theory]
        [ClassData(typeof(DestinationResultsCases))]
        public async Task SaveResults_SucceedsOnlyIfEveryRegisteredDestinationAcceptsTheBatch(
            TestCase<DestinationResults> testCase
        )
        {
            // Arrange.
            var results = testCase.Value;
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var first = new StubOutputter(results.FirstSucceeded);
            var last = new StubOutputter(results.LastSucceeded);
            var removed = new StubOutputter(success: false);
            manager.Add(first);
            manager.Add(first);
            manager.Add(last);
            manager.Add(removed);
            manager.Remove(removed);
            var flow = manager.CreateFlow(StorageName);
            await flow.ProcessAsync(CreateSingleRatingBatch()).WaitAsync(Timeout);

            // Act.
            bool saved = await manager.SaveResults(flow, StorageName).WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            saved.Should().Be(results.ExpectedSuccess);
            first.SaveCount.Should().Be(1);
            last.SaveCount.Should().Be(1);
            removed.SaveCount.Should().Be(0);
        }

        [Fact]
        public async Task SaveResults_FailsWhenThereAreNoDestinations()
        {
            // Arrange.
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var flow = manager.CreateFlow(StorageName);
            await flow.ProcessAsync(CreateSingleRatingBatch()).WaitAsync(Timeout);

            // Act.
            bool saved = await manager.SaveResults(flow, StorageName).WaitAsync(Timeout);

            // Assert.
            saved.Should().BeFalse();
        }

        #endregion

        #region Helper Methods

        private static OutputManager CreateManagerWithAllArguments(string defaultStorageName)
        {
            return new OutputManager(defaultStorageName);
        }

        private static RatingDataContainer[] CreateSingleRatingBatch()
        {
            return new[] { CreateRating(1, 4.5, Guid.Empty) };
        }

        private static RatingDataContainer CreateRating(int id, double score, Guid ratingId)
        {
            // Reverse the vote order so that sorting by the wrong field changes the result.
            var item = new BasicInfo(id, $"Film {id}", 20, voteAverage: 10 - score);
            return new RatingDataContainer(item, score, ratingId);
        }

        #endregion
    }
}
