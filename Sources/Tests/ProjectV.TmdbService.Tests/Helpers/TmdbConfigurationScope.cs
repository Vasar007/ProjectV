using System;
using System.Reflection;

namespace ProjectV.TmdbService.Tests.Helpers
{
    // The configuration is global, and its public members cannot remove it.
    internal sealed class TmdbConfigurationScope : IDisposable
    {
        private static readonly FieldInfo ConfigurationField = typeof(TmdbServiceConfiguration).GetField(
            "_configuration",
            BindingFlags.Static | BindingFlags.NonPublic
        ) ?? throw new MissingFieldException(nameof(TmdbServiceConfiguration), "_configuration");

        private readonly object? _previousConfiguration = ConfigurationField.GetValue(null);

        public TmdbConfigurationScope()
        {
            ConfigurationField.SetValue(null, null);
        }

        public void Dispose()
        {
            ConfigurationField.SetValue(null, _previousConfiguration);
        }
    }
}
