using System;
using ProjectV.InputProcessing.Tests.TestCases;
using ProjectV.IO.Input.File;

namespace ProjectV.InputProcessing.Tests.Helpers
{
    internal static class CsvInput
    {
        public static string TitleSelection => string.Join(
            Environment.NewLine,
            "Status,Thing Name",
            $",{CsvTitleSelectionCases.RepeatedTitle}",
            ",",
            $",\"{CsvTitleSelectionCases.QuotedTitle}\"",
            $"Watched,{CsvTitleSelectionCases.WatchedTitle}",
            $",{CsvTitleSelectionCases.RepeatedTitle}",
            string.Empty
        );

        public static LocalFileReader CreateReader(bool filterByStatus)
        {
            IFileReader reader = filterByStatus ? new FilterFileReader() : new SimpleFileReader();
            return new LocalFileReader(reader);
        }
    }
}
