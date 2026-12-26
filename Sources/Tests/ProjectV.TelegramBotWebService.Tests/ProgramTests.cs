using System;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Xunit;

namespace ProjectV.TelegramBotWebService.Tests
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
            string[] arguments =
            [
                "--urls=http://127.0.0.1:0",
                "--TelegramBotWebServiceOptions:WorkingMode=UnknownMode",
            ];

            // Act.
            var exitCode = await Task.Run(() => entryPoint.Invoke(obj: null, parameters: [arguments]))
                .WaitAsync(TimeSpan.FromSeconds(15));

            // Assert.
            exitCode.Should().Be(expectedExitCode);
        }
    }
}
