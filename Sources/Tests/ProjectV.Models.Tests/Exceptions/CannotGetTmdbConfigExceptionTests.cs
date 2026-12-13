using System;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.Models.Exceptions;
using Xunit;

namespace ProjectV.Models.Tests.Exceptions
{
    [Trait("Category", "Unit")]
    public sealed class CannotGetTmdbConfigExceptionTests
    {
        public CannotGetTmdbConfigExceptionTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_WithMessage_PreservesTheFailureDescription()
        {
            // Arrange.
            const string message = "TMDb returned no image configuration.";

            // Act.
            var error = new CannotGetTmdbConfigException(message);

            // Assert.
            error.Message.Should().Be(message);
        }

        [Fact]
        public void Constructor_WithCause_PreservesTheDescriptionAndOriginalException()
        {
            // Arrange.
            const string message = "The TMDb configuration request failed.";
            var cause = new TimeoutException("The request timed out.");

            // Act.
            var error = new CannotGetTmdbConfigException(message, cause);

            // Assert.
            using var scope = new AssertionScope();
            error.Message.Should().Be(message);
            error.InnerException.Should().BeSameAs(cause);
        }

        #endregion
    }
}
