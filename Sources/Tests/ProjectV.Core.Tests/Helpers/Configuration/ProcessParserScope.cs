using System;
using System.Runtime.Loader;

namespace ProjectV.Core.Tests.Helpers.Configuration
{
    internal sealed class ProcessParserScope : IDisposable
    {
        private const string Variable = "ProjectV";

        private readonly string? _previous = Environment.GetEnvironmentVariable(Variable);
        private readonly AssemblyLoadContext _context = new(null, isCollectible: true);

        public Func<string, int, int> GetValueOrDefault { get; }

        public ProcessParserScope(string value)
        {
            try
            {
                Environment.SetEnvironmentVariable(Variable, value);
                // The parser caches its first read. Keep that cache local to this case.
                var parser = typeof(EnvironmentVariablesParser);
                var assembly = _context.LoadFromAssemblyPath(parser.Assembly.Location);
                var method = assembly.GetType(parser.FullName!)!.GetMethod(nameof(EnvironmentVariablesParser.GetValueOrDefault))!;
                GetValueOrDefault = method.MakeGenericMethod(typeof(int)).CreateDelegate<Func<string, int, int>>();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            try
            {
                Environment.SetEnvironmentVariable(Variable, _previous);
            }
            finally
            {
                _context.Unload();
            }
        }
    }
}
