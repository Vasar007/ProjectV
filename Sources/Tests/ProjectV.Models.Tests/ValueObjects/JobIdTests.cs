using System;
using ProjectV.Models.Internal.Jobs;
using Xunit;

namespace ProjectV.Models.Tests.ValueObjects
{
    [Trait("Category", "Unit")]
    public sealed class JobIdTests : GuidIdTests<JobId>
    {
        public JobIdTests()
        {
        }

        #region Helper Methods

        protected override JobId None => JobId.None;

        protected override JobId Create()
        {
            return JobId.Create();
        }

        protected override JobId Wrap(Guid value)
        {
            return JobId.Wrap(value);
        }

        protected override JobId Parse(string text)
        {
            return JobId.Parse(text);
        }

        protected override bool TryParse(string? text, out JobId result)
        {
            return JobId.TryParse(text, out result);
        }

        protected override Guid GetValue(JobId id)
        {
            return id.Value;
        }

        protected override bool IsSpecified(JobId id)
        {
            return id.IsSpecified;
        }

        #endregion
    }
}
