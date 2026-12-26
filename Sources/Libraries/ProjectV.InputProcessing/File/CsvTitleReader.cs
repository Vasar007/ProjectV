using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;

namespace ProjectV.IO.Input.File
{
    internal static class CsvTitleReader
    {
        public static IEnumerable<string> Read(string path, string title, string? status = null)
        {
            string separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            if (separator != "," && HasCommaHeaders(path, title, status))
            {
                separator = ",";
            }

            return ReadTitles(path, separator, title, status).Where(name => !string.IsNullOrEmpty(name)).Distinct();
        }

        private static bool HasCommaHeaders(string path, string title, string? status)
        {
            try
            {
                // A quoted column name can span lines or contain the regional separator.
                using var reader = new StreamReader(path);
                using var csv = CsvReader.Create(reader, new CsvReaderOptions { Separator = ',' });
                return csv.Headers.Count > 1 && csv.TryGetFieldIndex(title, out _) &&
                    (status is null || csv.TryGetFieldIndex(status, out _));
            }
            catch (CsvFormatException)
            {
                return false;
            }
        }

        private static IEnumerable<string> ReadTitles(string path, string separator, string title, string? status)
        {
            using var reader = OpenReader(path, separator, out char delimiter);
            var options = new CsvReaderOptions
            {
                Separator = delimiter,
                MalformedData = CsvMalformedDataHandling.Throw,
                MissingField = CsvMissingFieldHandling.Throw,
            };

            using var csv = CsvReader.Create(reader, options);
            if (csv.Headers.Count == 0)
            {
                throw new InvalidDataException("The CSV file has no header.");
            }

            while (csv.Read())
            {
                if (status is null || string.IsNullOrEmpty(csv.GetString(status)))
                {
                    string name = csv.GetString(title);
                    if (csv.Headers.Count == 1 && csv.FieldCount > 1)
                    {
                        // Drop empty trailing fields, but keep separators inside a quoted title.
                        int count = csv.FieldCount;
                        while (count > 1 && string.IsNullOrEmpty(csv.GetString(count - 1)))
                        {
                            --count;
                        }

                        var parts = Enumerable.Range(0, count).Select(index => csv.GetString(index));
                        name = string.Join(delimiter, parts);
                    }

                    yield return separator.Length == 1 && separator[0] == delimiter
                        ? name
                        : name.Replace(delimiter.ToString(), separator, StringComparison.Ordinal);
                }
            }
        }

        private static TextReader OpenReader(string path, string separator, out char delimiter)
        {
            if (separator is [var value] && char.IsAscii(value))
            {
                delimiter = value;
                return new StreamReader(path);
            }

            // CsvHelper needs an ASCII delimiter. Use a character absent from the source
            // so that quoted titles can recover the original separator without ambiguity.
            string text = System.IO.File.ReadAllText(path);
            foreach (char candidate in "\u001f\u001e\u001d\u001c\t")
            {
                if (!text.Contains(candidate))
                {
                    delimiter = candidate;
                    return new StringReader(text.Replace(separator, candidate.ToString(), StringComparison.Ordinal));
                }
            }

            throw new InvalidDataException("No unused delimiter is available for this CSV file.");
        }
    }
}
