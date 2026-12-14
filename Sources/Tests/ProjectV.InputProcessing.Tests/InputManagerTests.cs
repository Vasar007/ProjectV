using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.IO.Input;
using ProjectV.IO.Input.WebService;
using Xunit;

namespace ProjectV.InputProcessing.Tests
{
    [Trait("Category", "Integration")]
    public sealed class InputManagerTests
    {
        private const string DefaultStorageName = "default";

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        public InputManagerTests()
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
        public void Registration_RejectsNullInputs()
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
        public void Remove_RegisteredInput_ReturnsTrueOnlyOnTheFirstCall()
        {
            // Arrange.
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var input = CreateInput([]);
            manager.Add(input);

            // Act.
            bool removed = manager.Remove(input);
            bool removedAgain = manager.Remove(input);

            // Assert.
            using var scope = new AssertionScope();
            removed.Should().BeTrue();
            removedAgain.Should().BeFalse();
        }

        #endregion

        #region CreateFlow Tests

        [Fact]
        public async Task CreateFlow_ReadsEachDistinctTitleFromTheRemainingInputs()
        {
            // Arrange.
            const string storageName = "films";
            const string repeatedTitle = "Dune";
            const string shortestAcceptedTitle = "Her";
            const string secondInputTitle = "Arrival";
            var manager = CreateManagerWithAllArguments(DefaultStorageName);
            var first = CreateInput([repeatedTitle, repeatedTitle, shortestAcceptedTitle]);
            var second = CreateInput([secondInputTitle]);
            var removed = CreateInput(["Blade Runner"]);
            manager.Add(first);
            manager.Add(second);
            manager.Add(removed);
            manager.Remove(removed);
            var received = new ConcurrentBag<string>();
            var sink = new ActionBlock<string>(received.Add);

            // Act.
            var flow = manager.CreateFlow("catalog");
            using var link = flow.OutputBlock.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
            await flow.ProcessAsync(new[] { storageName }).WaitAsync(Timeout);
            await sink.Completion.WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            received.Should().BeEquivalentTo(new[] { repeatedTitle, shortestAcceptedTitle, secondInputTitle });
            first.StorageName.Should().Be(storageName);
            second.StorageName.Should().Be(storageName);
            removed.StorageName.Should().BeEmpty();
        }

        #endregion

        #region Helper Methods

        private static InputManager CreateManagerWithAllArguments(string defaultStorageName)
        {
            return new InputManager(defaultStorageName);
        }

        private static InputTransmitter CreateInput(string[] titles)
        {
            return new InputTransmitter(titles);
        }

        #endregion
    }
}
