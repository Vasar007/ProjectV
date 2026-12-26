using System;
using System.Globalization;
using System.IO;

namespace ProjectV.Tests.Files
{
    internal sealed class CsvTestScope : IDisposable
    {
        private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;
        private readonly string _extension;

        private string? _filePath;

        public string FilePath => _filePath ??= Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}{_extension}");

        public CsvTestScope(CultureInfo culture, string extension = ".CSV")
        {
            _extension = extension;
            CultureInfo.CurrentCulture = culture;
        }

        public static CsvTestScope WithSeparator(string separator)
        {
            var culture = (CultureInfo) CultureInfo.InvariantCulture.Clone();
            culture.TextInfo.ListSeparator = separator;
            return new CsvTestScope(culture);
        }

        public void Write(string contents)
        {
            File.WriteAllText(FilePath, contents);
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _previousCulture;
            if (_filePath is not null)
            {
                File.Delete(_filePath);
            }
        }
    }
}
