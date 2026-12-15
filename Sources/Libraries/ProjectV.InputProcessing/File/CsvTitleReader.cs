using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CsvHelper;
using Microsoft.VisualBasic.FileIO;

namespace ProjectV.IO.Input.File
{
    internal static class CsvTitleReader
    {
        public static IEnumerable<string> Read(string path, string title, string? status = null)
        {
            string separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            var titles = separator is [var value] && char.IsAscii(value)
                ? ReadAscii(path, value, title, status)
                : ReadRegional(path, separator, title, status);

            return titles.Where(name => !string.IsNullOrEmpty(name)).Distinct();
        }

        private static IEnumerable<string> ReadAscii(string path, char separator, string title, string? status)
        {
            var options = new CsvReaderOptions
            {
                Separator = separator,
                MalformedData = CsvMalformedDataHandling.Throw,
                MissingField = CsvMissingFieldHandling.Throw,
            };

            using var reader = new StreamReader(path);
            using var csv = CsvReader.Create(reader, options);
            if (csv.Headers.Count == 0)
            {
                throw new InvalidDataException("The CSV file has no header.");
            }

            while (csv.Read())
            {
                if (status is null || string.IsNullOrEmpty(csv.GetString(status)))
                {
                    yield return csv.GetString(title);
                }
            }
        }

        // CsvHelper accepts only single ASCII separators. Keep the regional format for other separators.
        private static IEnumerable<string> ReadRegional(string path, string separator, string title, string? status)
        {
            using var parser = new TextFieldParser(path)
            {
                HasFieldsEnclosedInQuotes = true,
                TrimWhiteSpace = false,
            };
            parser.SetDelimiters(separator);
            var headers = parser.ReadFields() ?? throw new InvalidDataException("The CSV file has no header.");
            int titleIndex = Array.IndexOf(headers, title);
            int statusIndex = status is null ? -1 : Array.IndexOf(headers, status);
            if (titleIndex < 0 || (status is not null && statusIndex < 0))
            {
                throw new InvalidDataException("The CSV file lacks a required column.");
            }

            while (parser.ReadFields() is { } fields)
            {
                if (statusIndex < 0 || string.IsNullOrEmpty(fields[statusIndex]))
                {
                    yield return fields[titleIndex];
                }
            }
        }
    }
}
