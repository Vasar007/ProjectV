using System;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using NLog;
using NLog.Config;
using NLog.Targets;
using NLog.Targets.Wrappers;
using Xunit;

namespace ProjectV.Core.Tests.Logging
{
    [Trait("Category", "Integration")]
    public sealed class NLogConfigurationTests
    {
        public NLogConfigurationTests()
        {
        }

        #region Configuration Tests

        [Fact]
        public void Load_ApplicationConfiguration_RoutesDebugMessagesToTheFile()
        {
            // Arrange.
            const string firstLine = "First line";
            const string secondLine = "Second line";
            var path = Path.Combine(AppContext.BaseDirectory, "NLog.config");
            using var factory = new LogFactory();

            // Act.
            var configuration = new XmlLoggingConfiguration(path, factory);
            factory.Configuration = configuration;
            var logger = factory.GetLogger(nameof(NLogConfigurationTests));
            var logEvent = new LogEventInfo(LogLevel.Debug, logger.Name, $"{firstLine}\n{secondLine}");

            // Assert.
            factory.ThrowConfigExceptions.Should().BeTrue();
            logger.IsDebugEnabled.Should().BeTrue();
            logger.IsTraceEnabled.Should().BeFalse();
            var rule = configuration.LoggingRules.Should().ContainSingle().Which;
            rule.LoggerNamePattern.Should().Be("*");
            var target = rule.Targets.Should().ContainSingle().Which;
            var wrapper = target.Should().BeOfType<AsyncTargetWrapper>().Which;
            var file = wrapper.WrappedTarget.Should().BeOfType<FileTarget>().Which;
            file.KeepFileOpen.Should().BeFalse();
            file.Layout.Render(logEvent).Should().Contain($"{firstLine} {secondLine}");
        }

        [Fact]
        public void Render_FileName_UsesThePlatformDataDirectoryAndEventDate()
        {
            // Arrange.
            var path = Path.Combine(AppContext.BaseDirectory, "NLog.config");
            using var factory = new LogFactory();
            var configuration = new XmlLoggingConfiguration(path, factory);
            factory.Configuration = configuration;
            var file = configuration.AllTargets.OfType<FileTarget>().Single();
            var logEvent = new LogEventInfo
            {
                TimeStamp = new DateTime(2025, 6, 12, 12, 0, 0, DateTimeKind.Local),
            };
            var folder = OperatingSystem.IsLinux()
                ? Environment.SpecialFolder.LocalApplicationData
                : Environment.SpecialFolder.CommonApplicationData;
            var root = Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);

            // Act.
            var fileName = file.FileName.Render(logEvent);

            // Assert.
            Path.GetFullPath(fileName).Should().Be(Path.Combine(root, "ProjectV", "logs", "2025-06-12.log"));
        }

        #endregion
    }
}
