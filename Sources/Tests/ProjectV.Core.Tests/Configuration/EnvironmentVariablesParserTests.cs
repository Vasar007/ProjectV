using System;
using AwesomeAssertions;
using ProjectV.Core.Tests.Helpers.Configuration;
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
    }
}
