using System;
using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Core.ShellBuilders;
using ProjectV.Core.Tests.Helpers.Generators.Shells;
using ProjectV.Core.Tests.Helpers.Stubs.ShellBuilders;
using Xunit;

namespace ProjectV.Core.Tests.ShellBuilders
{
    [Trait("Category", "Unit")]
    public sealed class ShellBuilderDirectorTests
    {
        public ShellBuilderDirectorTests()
        {
        }

        [Fact]
        public void Constructor_RejectsNullBuilder()
        {
            // Arrange.
            var actions = new List<Action> { () => CreateDirector(null!) };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("shellBuilder");
            }
        }

        [Fact]
        public void ChangeShellBuilder_RejectsNullAndKeepsTheOriginalBuilder()
        {
            // Arrange.
            using var original = CreateBuilder();
            var director = CreateDirector(original);
            var actions = new List<Action> { () => director.ChangeShellBuilder(null!) };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("newBuilder");
            }

            director.MakeShell().Should().BeSameAs(original.Result);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MakeShell_RunsEachStepInOrderOnTheActiveBuilder(bool replace)
        {
            // Arrange.
            using var original = CreateBuilder();
            using var replacement = CreateBuilder();
            var director = CreateDirector(original);
            if (replace)
            {
                director.ChangeShellBuilder(replacement);
            }

            // Act.
            var result = director.MakeShell();

            // Assert.
            using var scope = new AssertionScope();
            var active = replace ? replacement : original;
            var inactive = replace ? original : replacement;
            result.Should().BeSameAs(active.Result);
            inactive.Calls.Should().BeEmpty();
            active.Calls.Should().Equal(
                nameof(IShellBuilder.Reset),
                nameof(IShellBuilder.BuildMessageHandler),
                nameof(IShellBuilder.BuildInputManager),
                nameof(IShellBuilder.BuildCrawlersManager),
                nameof(IShellBuilder.BuildAppraisersManager),
                nameof(IShellBuilder.BuildOutputManager),
                nameof(IShellBuilder.GetResult)
            );
        }

        #region Helper Methods

        private static StubShellBuilder CreateBuilder()
        {
            return ShellDataGenerator.Instance.CreateBuilder();
        }

        private static ShellBuilderDirector CreateDirector(IShellBuilder builder)
        {
            return new ShellBuilderDirector(builder);
        }

        #endregion
    }
}
