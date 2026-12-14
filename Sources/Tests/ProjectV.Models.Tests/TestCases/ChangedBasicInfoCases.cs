using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.Models.Tests.TestCases
{
    public sealed record BasicInfoFields(int ItemId, string Title, int VoteCount, double VoteAverage);

    internal sealed class ChangedBasicInfoCases : TestCaseSource<BasicInfoFields>
    {
        // A zero baseline avoids rounding the difference at the exact tolerance.
        public static BasicInfoFields Original { get; } = new(
            ItemId: 42,
            Title: "Arrival",
            VoteCount: 100,
            VoteAverage: 0.0
        );

        public ChangedBasicInfoCases()
        {
        }

        protected override IEnumerable<BasicInfoFields> GetCases()
        {
            yield return Original with { ItemId = Original.ItemId + 1 };
            yield return Original with { Title = Original.Title.ToLowerInvariant() };
            yield return Original with { VoteCount = Original.VoteCount + 1 };
            yield return Original with { VoteAverage = 0.000001 };
        }
    }
}
