using System;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Core.Tests.Helpers.Configuration;
using ProjectV.Core.Tests.Helpers.Logging;
using Xunit;

namespace ProjectV.Core.Tests.Configuration
{
    [CollectionDefinition(nameof(EnvironmentVariablesParser), DisableParallelization = true)]
    public sealed class EnvironmentCollection
    {
        public EnvironmentCollection()
        {
        }
    }

    [Collection(nameof(EnvironmentVariablesParser))]
    [Trait("Category", "Integration")]
    public sealed class EnvironmentVariablesParserTests
    {
        public EnvironmentVariablesParserTests()
        {
        }

        [Fact]
        public void GetValueOrDefault_ReadsProcessValuesOnlyOnUnix()
        {
            // Arrange.
            const string key = "SyntheticProcessOption";
            using var parser = new ProcessParserScope($"{key}=43");

            // Act.
            int value = parser.GetValueOrDefault(key, -1);

            // Assert.
            value.Should().Be(OperatingSystem.IsWindows() ? -1 : 43);
        }

        [Theory]
        [InlineData("BrokenOption=;SyntheticProcessOption=43")]
        [InlineData("text without a separator;SyntheticProcessOption=43")]
        [InlineData("=text without a key;SyntheticProcessOption=43")]
        [InlineData("SyntheticProcessOption=43;SyntheticProcessOption=44")]
        [InlineData("SyntheticProcessOption=;SyntheticProcessOption=43;SyntheticProcessOption=44")]
        public void GetValueOrDefault_BadEntryInTheVariable_KeepsTheOtherValuesOnUnix(string variable)
        {
            // Arrange.
            using var parser = new ProcessParserScope(variable);

            // Act.
            int value = parser.GetValueOrDefault("SyntheticProcessOption", -1);

            // Assert.
            value.Should().Be(OperatingSystem.IsWindows() ? -1 : 43);
        }

        [Fact]
        public void GetValueOrDefault_BadEntriesInTheVariable_LogsTheKeysWithoutTheValuesOnUnix()
        {
            // Arrange.
            const string emptyKey = "EmptySyntheticOption";
            const string repeatedKey = "RepeatedSyntheticOption";
            const string secret = "synthetic-secret";
            using var log = new LogCaptureScope();
            using var parser = new ProcessParserScope(
                $"{emptyKey}=;{repeatedKey}={secret};{repeatedKey}={secret};{secret};={secret}"
            );

            // Act.
            parser.GetValueOrDefault("UnrelatedSyntheticOption", -1);

            // Assert.
            using var scope = new AssertionScope();
            string messages = string.Join('\n', log.Messages);
            messages.Contains(emptyKey).Should().Be(!OperatingSystem.IsWindows());
            messages.Contains(repeatedKey).Should().Be(!OperatingSystem.IsWindows());
            messages.Should().NotContain(secret);
            if (!OperatingSystem.IsWindows())
            {
                log.Messages.Should().Contain("Ignored entry 4 of the 'ProjectV' variable: it has no key.");
                log.Messages.Should().Contain("Ignored entry 5 of the 'ProjectV' variable: it has no key.");
            }
        }
    }
}
