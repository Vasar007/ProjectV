using System;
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
