using System;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using NLog;
using ProjectV.Core.Tests.Helpers.Logging;
using Xunit;

namespace ProjectV.Core.Tests.Logging
{
    [Trait("Category", "Unit")]
    public sealed class ReplaceNewLinesRendererTests
    {
        public ReplaceNewLinesRendererTests()
        {
        }

        [Fact]
        public void Render_AnotherEventInProgress_KeepsThePrefixOfEachEvent()
        {
            // Arrange.
            var render = new OverlappingRender(CreateEvent("first"), CreateEvent("second"));

            // Act.
            var result = render.Run();

            // Assert.
            using var scope = new AssertionScope();
            result.FirstText.Should().Be("error[first] stack");
            result.SecondText.Should().Be("error[second] stack");
        }

        #region Helper Methods

        private static LogEventInfo CreateEvent(string loggerName)
        {
            return new LogEventInfo(LogLevel.Error, loggerName, $"error{Environment.NewLine}stack");
        }

        #endregion
    }
}
