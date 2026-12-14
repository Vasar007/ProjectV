using System.Collections.Generic;
using ProjectV.Tests.Cases;

namespace ProjectV.InputProcessing.Tests.TestCases
{
    public sealed record CsvTitleSelection(bool FilterByStatus, string[] ExpectedTitles)
    {
        public override string ToString()
        {
            return FilterByStatus ? "Skip watched titles" : "Include watched titles";
        }
    }

    internal sealed class CsvTitleSelectionCases : TestCaseSource<CsvTitleSelection>
    {
        public const string RepeatedTitle = "Dune";
        public const string QuotedTitle = "Arrival, Part 1";
        public const string WatchedTitle = "Moon";

        public CsvTitleSelectionCases()
        {
        }

        protected override IEnumerable<CsvTitleSelection> GetCases()
        {
            yield return new CsvTitleSelection(
                FilterByStatus: false,
                ExpectedTitles: [RepeatedTitle, QuotedTitle, WatchedTitle]
            );
            yield return new CsvTitleSelection(FilterByStatus: true, ExpectedTitles: [RepeatedTitle, QuotedTitle]);
        }
    }
}
