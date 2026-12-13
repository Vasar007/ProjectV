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
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        #region Constructor Tests

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Constructor_RejectsBlankDefaultStorage(string name)
        {
            // Arrange.
            Action create = () => CreateManagerWithAllArguments(name);

            // Act. / Assert.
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

            // Act. / Assert.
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
            var manager = CreateManagerWithAllArguments("default");
            var actions = new List<Action>
            {
                () => manager.Add(item: null!),
                () => manager.Remove(item: null!),
            };

            // Act. / Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("item");
            }
        }

        #endregion

        #region CreateFlow Tests

        [Fact]
        public async Task CreateFlow_ReadsEachDistinctTitleFromTheRemainingInputs()
        {
            // Arrange.
            var manager = CreateManagerWithAllArguments("default");
            var first = CreateInput("Dune", "Dune", "Solaris");
            var second = CreateInput("Arrival");
            var removed = CreateInput("Blade Runner");
            manager.Add(first);
            manager.Add(second);
            manager.Add(removed);
            manager.Remove(removed);
            var received = new ConcurrentBag<string>();
            var sink = new ActionBlock<string>(received.Add);

            // Act.
            var flow = manager.CreateFlow("catalog");
            using var link = flow.OutputBlock.LinkTo(sink, new DataflowLinkOptions { PropagateCompletion = true });
            await flow.ProcessAsync(new[] { "films" }).WaitAsync(Timeout);
            await sink.Completion.WaitAsync(Timeout);

            // Assert.
            using var scope = new AssertionScope();
            received.Should().BeEquivalentTo(new[] { "Dune", "Solaris", "Arrival" });
            first.StorageName.Should().Be("films");
            second.StorageName.Should().Be("films");
            removed.StorageName.Should().BeEmpty();
        }

        #endregion

        #region Helper Methods

        private static InputManager CreateManagerWithAllArguments(string defaultStorageName)
        {
            return new InputManager(defaultStorageName);
        }

        private static InputTransmitter CreateInput(params string[] titles)
        {
            return new InputTransmitter(titles);
        }

        #endregion
    }
}
