using System;
using System.Runtime.Loader;
using AwesomeAssertions;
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
            const string name = "ProjectV";
            const string key = "SyntheticProcessOption";
            var previous = Environment.GetEnvironmentVariable(name);
            // The parser caches its first read. Isolate that cache from other tests.
            var context = new AssemblyLoadContext(null, isCollectible: true);
            try
            {
                Environment.SetEnvironmentVariable(name, $"{key}=43");
                var parser = typeof(EnvironmentVariablesParser);
                var assembly = context.LoadFromAssemblyPath(parser.Assembly.Location);
                var method = assembly.GetType(parser.FullName!)!.GetMethod(nameof(EnvironmentVariablesParser.GetValueOrDefault))!;
                var read = method.MakeGenericMethod(typeof(int)).CreateDelegate<Func<string, int, int>>();

                // Act.
                int value = read(key, -1);

                // Assert.
                value.Should().Be(OperatingSystem.IsWindows() ? -1 : 43);
            }
            finally
            {
                Environment.SetEnvironmentVariable(name, previous);
                context.Unload();
            }
        }
    }
}
