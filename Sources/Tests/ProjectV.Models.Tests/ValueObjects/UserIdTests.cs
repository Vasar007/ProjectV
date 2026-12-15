using System;
using AwesomeAssertions;
using ProjectV.Models.Users;
using Xunit;

namespace ProjectV.Models.Tests.ValueObjects
{
    [Trait("Category", "Unit")]
    public sealed class UserIdTests : GuidIdTests<UserId>
    {
        public UserIdTests()
        {
        }

        [Fact]
        public void TryParse_EmptyGuidInClaim_ReturnsFalseAndNoId()
        {
            // Arrange.
            var claim = Guid.Empty.ToString();

            // Act.
            var parsed = UserId.TryParse(claim, out var userId);

            // Assert.
            parsed.Should().BeFalse();
            userId.Should().Be(UserId.None);
        }

        #region Helper Methods

        protected override UserId None => UserId.None;

        protected override UserId Create()
        {
            return UserId.Create();
        }

        protected override UserId Wrap(Guid value)
        {
            return UserId.Wrap(value);
        }

        protected override UserId Parse(string text)
        {
            return UserId.Parse(text);
        }

        protected override bool TryParse(string? text, out UserId result)
        {
            return UserId.TryParse(text, out result);
        }

        protected override Guid GetValue(UserId id)
        {
            return id.Value;
        }

        protected override bool IsSpecified(UserId id)
        {
            return id.IsSpecified;
        }

        #endregion
    }
}
