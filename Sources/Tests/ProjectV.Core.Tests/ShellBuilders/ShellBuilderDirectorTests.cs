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
            using var shell = CreateShell();
            var director = CreateDirector(CreateBuilder(shell));
            var actions = new List<Action> { () => director.ChangeShellBuilder(null!) };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("newBuilder");
            }

            director.MakeShell().Should().BeSameAs(shell);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MakeShell_RunsEachStepInOrderOnTheActiveBuilder(bool replace)
        {
            // Arrange.
            using var first = CreateShell();
            using var second = CreateShell();
            var original = CreateBuilder(first);
            var replacement = CreateBuilder(second);
            var director = CreateDirector(original);
            if (replace)
            {
                director.ChangeShellBuilder(replacement);
            }

            // Act.
            var result = director.MakeShell();

            // Assert.
            using var scope = new AssertionScope();
            result.Should().BeSameAs(replace ? second : first);
            var active = replace ? replacement : original;
            var inactive = replace ? original : replacement;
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

        private static ShellBuilderDirector CreateDirector(IShellBuilder builder)
        {
            return new ShellBuilderDirector(builder);
        }

        private static StubShellBuilder CreateBuilder(Shell shell)
        {
            return new StubShellBuilder(shell);
        }

        private static Shell CreateShell()
        {
            return ShellDataGenerator.Instance.CreateShell();
        }

        #endregion
    }
}
