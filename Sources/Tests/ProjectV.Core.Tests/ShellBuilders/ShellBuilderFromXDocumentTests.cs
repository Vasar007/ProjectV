using System;
using System.Collections.Generic;
using System.Xml.Linq;
using AwesomeAssertions;
using ProjectV.Appraisers;
using ProjectV.Core.ShellBuilders;
using ProjectV.Crawlers;
using ProjectV.IO.Input;
using ProjectV.IO.Output;
using ProjectV.Tests;
using Xunit;

namespace ProjectV.Core.Tests.ShellBuilders
{
    [Trait("Category", "Unit")]
    public sealed class ShellBuilderFromXDocumentTests
    {
        public ShellBuilderFromXDocumentTests()
        {
        }

        [Fact]
        public void Constructor_RejectsMissingDocumentOrRoot()
        {
            // Arrange.
            var cases = new List<NullArgumentCase>
            {
                new(() => CreateBuilder(null!), "configuration"),
                new(() => CreateBuilder(new XDocument()), "Root"),
            };

            // Act & Assert.
            foreach (var testCase in cases)
            {
                testCase.Act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(testCase.ParameterName);
            }
        }

        [Fact]
        public void BuildMessageHandler_MissingElement_NamesTheRequiredSetting()
        {
            // Arrange.
            var builder = CreateBuilder(CreateConfiguration());

            // Act.
            Action build = builder.BuildMessageHandler;

            // Assert.
            build.Should().ThrowExactly<InvalidOperationException>().WithMessage("*MessageHandler*");
        }

        [Fact]
        public void GetResult_BeforeBuild_RequiresTheInputManager()
        {
            // Arrange.
            var builder = CreateBuilder(CreateConfiguration());

            // Act.
            Action act = () => builder.GetResult();

            // Assert.
            act.Should().ThrowExactly<InvalidOperationException>().WithMessage("*InputManager*");
        }

        [Theory]
        [InlineData(nameof(InputManager))]
        [InlineData(nameof(CrawlersManager))]
        [InlineData(nameof(AppraisersManager))]
        [InlineData(nameof(OutputManager))]
        public void Reset_DiscardsEachManagerFromThePreviousBuild(string omittedManager)
        {
            // Arrange.
            var builder = CreateBuilder(CreateConfiguration());
            var steps = new Dictionary<string, Action>
            {
                [nameof(InputManager)] = builder.BuildInputManager,
                [nameof(CrawlersManager)] = builder.BuildCrawlersManager,
                [nameof(AppraisersManager)] = builder.BuildAppraisersManager,
                [nameof(OutputManager)] = builder.BuildOutputManager,
            };
            foreach (var step in steps.Values)
            {
                step();
            }

            using var first = builder.GetResult();

            // Act.
            builder.Reset();
            foreach (var (manager, step) in steps)
            {
                if (manager != omittedManager)
                {
                    step();
                }
            }

            Action act = () => builder.GetResult();

            // Assert.
            act.Should().ThrowExactly<InvalidOperationException>().WithMessage($"*{omittedManager}*");
        }

        #region Helper Methods

        private static ShellBuilderFromXDocument CreateBuilder(XDocument configuration)
        {
            return new ShellBuilderFromXDocument(configuration);
        }

        private static XDocument CreateConfiguration()
        {
            var shell = new XElement(
                "ShellConfig",
                new XElement("InputManager", new XAttribute("DefaultInStorageName", "source.csv")),
                new XElement("CrawlersManager", new XAttribute("CrawlersOutputFlag", true)),
                new XElement("AppraisersManager", new XAttribute("AppraisersOutputFlag", false)),
                new XElement("OutputManager", new XAttribute("DefaultOutStorageName", "ratings.csv"))
            );
            return new XDocument(new XElement("ConfigurationXml", shell));
        }

        #endregion
    }
}
