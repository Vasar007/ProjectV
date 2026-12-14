using System;
using System.Collections.Generic;
using System.Xml.Linq;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Appraisers;
using ProjectV.Core.Tests.Helpers.Generators.Shells;
using ProjectV.Core.Tests.Helpers.Stubs.Crawlers;
using ProjectV.Crawlers;
using ProjectV.IO.Input;
using ProjectV.IO.Output;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Core.Tests
{
    [Trait("Category", "Unit")]
    public sealed class ShellTests
    {
        public ShellTests()
        {
        }

        [Fact]
        public void Constructor_KeepsEachManager()
        {
            // Arrange.
            var input = CreateInputManager();
            using var crawlers = CreateCrawlersManager();
            var appraisers = CreateAppraisersManager();
            var output = CreateOutputManager();

            // Act.
            using var shell = CreateShell(input, crawlers, appraisers, output);

            // Assert.
            using var scope = new AssertionScope();
            shell.InputManager.Should().BeSameAs(input);
            shell.CrawlersManager.Should().BeSameAs(crawlers);
            shell.AppraisersManager.Should().BeSameAs(appraisers);
            shell.OutputManager.Should().BeSameAs(output);
        }

        [Fact]
        public void Constructor_RejectsEachMissingManager()
        {
            // Arrange.
            var input = CreateInputManager();
            using var crawlers = CreateCrawlersManager();
            var appraisers = CreateAppraisersManager();
            var output = CreateOutputManager();
            var cases = new List<NullArgumentCase>
            {
                new(() => CreateShell(null!, crawlers, appraisers, output), "inputManager"),
                new(() => CreateShell(input, null!, appraisers, output), "crawlersManager"),
                new(() => CreateShell(input, crawlers, null!, output), "appraisersManager"),
                new(() => CreateShell(input, crawlers, appraisers, null!), "outputManager"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Fact]
        public void Dispose_ReleasesTheRegisteredCrawler()
        {
            // Arrange.
            var crawler = CreateCrawler();
            using var crawlers = CreateCrawlersManager();
            crawlers.Add(crawler);
            var shell = CreateShell(CreateInputManager(), crawlers, CreateAppraisersManager(), CreateOutputManager());

            // Act.
            shell.Dispose();
            shell.Dispose();

            // Assert.
            crawler.DisposalCount.Should().Be(1);
        }

        [Fact]
        public void CreateBuilderDirector_RejectsNullConfiguration()
        {
            // Arrange.
            var actions = new List<Action> { () => Shell.CreateBuilderDirector(null!) };

            // Act & Assert.
            foreach (Action act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("configuration");
            }
        }

        [Fact]
        public void CreateBuilderDirector_DefersMissingHandlerValidationUntilBuild()
        {
            // Arrange.
            var director = Shell.CreateBuilderDirector(CreateConfiguration());

            // Act.
            Action act = () => director.MakeShell();

            // Assert.
            act.Should().ThrowExactly<InvalidOperationException>().WithMessage("*MessageHandler*");
        }

        #region Helper Methods

        private static Shell CreateShell(
            InputManager input,
            CrawlersManager crawlers,
            AppraisersManager appraisers,
            OutputManager output
        )
        {
            return ShellDataGenerator.Instance.CreateShell(input, crawlers, appraisers, output);
        }

        private static InputManager CreateInputManager()
        {
            return ShellDataGenerator.Instance.CreateInputManager();
        }

        private static CrawlersManager CreateCrawlersManager()
        {
            return ShellDataGenerator.Instance.CreateCrawlersManager();
        }

        private static AppraisersManager CreateAppraisersManager()
        {
            return ShellDataGenerator.Instance.CreateAppraisersManager();
        }

        private static OutputManager CreateOutputManager()
        {
            return ShellDataGenerator.Instance.CreateOutputManager();
        }

        private static StubCrawler CreateCrawler()
        {
            return new StubCrawler();
        }

        private static XDocument CreateConfiguration()
        {
            return XDocument.Parse("<Root><ShellConfig /></Root>");
        }

        #endregion
    }
}
