using System;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Xunit;

namespace ProjectV.ConfigurationWebService.Tests
{
    [Trait("Category", "Integration")]
    public sealed class ProgramTests
    {
        public ProgramTests()
        {
        }

        [Fact]
        public async Task Main_HostCannotStart_ReturnsAFailureExitCode()
        {
            // Arrange.
            const int expectedExitCode = -1;
            MethodInfo entryPoint = typeof(Startup).Assembly.EntryPoint!;
            // A host that starts by mistake must not use a real port or run forever.
            string[] arguments = ["--JwtOptions:SecretKey=", "--urls=http://127.0.0.1:0"];
            var timeout = TimeSpan.FromSeconds(30);

            // Act.
            var exitCode = await Task
                .Run(() => entryPoint.Invoke(obj: null, parameters: [arguments]))
                .WaitAsync(timeout);

            // Assert.
            exitCode.Should().Be(expectedExitCode);
        }
    }
}
