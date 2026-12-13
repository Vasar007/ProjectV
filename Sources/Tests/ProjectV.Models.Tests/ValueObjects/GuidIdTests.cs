using System;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Xunit;

namespace ProjectV.Models.Tests.ValueObjects
{
    public abstract class GuidIdTests<TId> where TId : struct
    {
        private const string KnownId = "89d851e2-d515-4498-92e9-86e33a750aef";
        private const string InvalidId = "not-an-id";

        protected GuidIdTests()
        {
        }

        #region Create Tests

        [Fact]
        public void Create_RepeatedCalls_ReturnDistinctSpecifiedIds()
        {
            // Arrange & Act.
            TId first = Create();
            TId second = Create();

            // Assert.
            using var scope = new AssertionScope();
            IsSpecified(first).Should().BeTrue();
            GetValue(first).Should().NotBe(Guid.Empty);
            first.Should().NotBe(second);
        }

        #endregion

        #region Wrap Tests

        [Fact]
        public void Wrap_ExistingGuid_PreservesTheValue()
        {
            // Arrange.
            var value = new Guid(KnownId);

            // Act.
            TId id = Wrap(value);

            // Assert.
            using var scope = new AssertionScope();
            GetValue(id).Should().Be(value);
            IsSpecified(id).Should().BeTrue();
        }

        [Fact]
        public void Wrap_EmptyGuid_RejectsTheReservedValue()
        {
            // Arrange & Act.
            Action wrap = () => Wrap(Guid.Empty);

            // Assert.
            wrap.Should().Throw<ArgumentException>().WithParameterName("id");
        }

        #endregion

        #region Parse Tests

        [Fact]
        public void Parse_ValidText_RecoversTheOriginalId()
        {
            // Arrange.
            var value = new Guid(KnownId);

            // Act.
            TId id = Parse(KnownId);

            // Assert.
            using var scope = new AssertionScope();
            GetValue(id).Should().Be(value);
            IsSpecified(id).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Parse_MissingText_IdentifiesTheArgument(string? text)
        {
            // Arrange & Act.
            Action parse = () => Parse(text!);

            // Assert.
            parse.Should().Throw<ArgumentException>().WithParameterName("rawId");
        }

        [Theory]
        [InlineData("  ")]
        [InlineData(InvalidId)]
        public void Parse_InvalidText_RejectsTheFormat(string text)
        {
            // Arrange & Act.
            Action parse = () => Parse(text);

            // Assert.
            parse.Should().ThrowExactly<FormatException>();
        }

        [Fact]
        public void Parse_AllZeroGuid_RejectsTheReservedValue()
        {
            // Arrange.
            const string text = "00000000-0000-0000-0000-000000000000";

            // Act.
            Action parse = () => Parse(text);

            // Assert.
            parse.Should().Throw<ArgumentException>();
        }

        #endregion

        #region TryParse Tests

        [Fact]
        public void TryParse_ValidText_ReturnsTheSpecifiedId()
        {
            // Arrange.
            var value = new Guid(KnownId);

            // Act.
            bool parsed = TryParse(KnownId, out TId id);

            // Assert.
            using var scope = new AssertionScope();
            parsed.Should().BeTrue();
            GetValue(id).Should().Be(value);
            IsSpecified(id).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(InvalidId)]
        public void TryParse_MissingOrInvalidText_ReturnsFalseAndNoId(string? text)
        {
            // Arrange & Act.
            bool parsed = TryParse(text, out TId id);

            // Assert.
            using var scope = new AssertionScope();
            parsed.Should().BeFalse();
            id.Should().Be(None);
            GetValue(id).Should().Be(Guid.Empty);
            IsSpecified(id).Should().BeFalse();
        }

        #endregion

        #region Helper Methods

        protected abstract TId None { get; }

        protected abstract TId Create();

        protected abstract TId Wrap(Guid value);

        protected abstract TId Parse(string text);

        protected abstract bool TryParse(string? text, out TId result);

        protected abstract Guid GetValue(TId id);

        protected abstract bool IsSpecified(TId id);

        #endregion
    }
}
