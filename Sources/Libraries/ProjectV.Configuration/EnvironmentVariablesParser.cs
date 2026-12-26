using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Acolyte.Assertions;
using ProjectV.Logging;
using ProjectV.Options;

namespace ProjectV
{
    /// <summary>
    /// Provides access to read environment variable values. Service reads only specified 
    /// environment variable and parse it.
    /// </summary>
    public static class EnvironmentVariablesParser
    {
        /// <summary>
        /// Logger instance for current class.
        /// </summary>
        private static readonly ILogger _logger =
            LoggerFactory.CreateLoggerFor(typeof(EnvironmentVariablesParser));

        /// <summary>
        /// Name of the environment variable to read.
        /// </summary>
        private static string EnvironmentVariableName { get; } = CommonConstants.ApplicationName;

        /// <summary>
        /// Specifies the target where the variable is located.
        /// </summary>
        private static EnvironmentVariableTarget DefaultVariableTarget { get; } =
            OperatingSystem.IsWindows() ? EnvironmentVariableTarget.User : EnvironmentVariableTarget.Process;

        private static StringSplitOptions DefaultStringSplitOptions { get; } =
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

        /// <summary>
        /// Stores parsed values from environment variable.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> _values =
            ParseEnvironmentVariableValue(
                Environment.GetEnvironmentVariable(EnvironmentVariableName, DefaultVariableTarget)
            );


        /// <summary>
        /// Gets value from dictionary with parsed values.
        /// </summary>
        /// <param name="variableName">Variable name to get value.</param>
        /// <returns>Raw value of specified key.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="variableName" /> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="variableName" /> isn't contained in the dictionary. -or-
        /// <paramref name="variableName" /> presents empty string.
        /// </exception>
        public static string GetValue(string variableName)
        {
            variableName.ThrowIfNullOrEmpty(nameof(variableName));

            if (!_values.TryGetValue(variableName, out string? value))
            {
                throw new ArgumentException(
                    $"Variable name \"{variableName}\" was not found in the environment values.",
                    nameof(variableName)
                );
            }
            return value;
        }

        /// <summary>
        /// Gets value from dictionary and converts it to specified type.
        /// </summary>
        /// <typeparam name="T">Type to convert.</typeparam>
        /// <param name="variableName">Variable name to get value.</param>
        /// <returns>Converted value of specified key.</returns>
        /// <exception cref="ArgumentException">
        /// <paramref name="variableName" /> isn't contained in the dictionary. -or-
        /// <paramref name="variableName" /> is <c>null</c> or presents empty.
        /// </exception>
        /// <exception cref="InvalidCastException">
        /// This conversion is not supported. -or- Value is <c>null</c> and conversion type is a
        /// value type. -or- Value does not implement the <see cref="IConvertible" /> interface.
        /// </exception>
        /// <exception cref="FormatException">
        /// Value is not in a format recognized by conversion type.
        /// </exception>
        /// <exception cref="OverflowException">
        /// Value represents a number that is out of the range of conversion type.
        /// </exception>
        /// <exception cref="ArgumentNullException">ConversionType is <c>null</c>.</exception>
        public static T GetValue<T>(string variableName)
            where T : IConvertible
        {
            string stringValue = GetValue(variableName);
            return (T) Convert.ChangeType(stringValue, typeof(T));
        }

        /// <summary>
        /// Tries to get value from dictionary and converts it to specified type or return default
        /// value.
        /// </summary>
        /// <typeparam name="T">Type to convert.</typeparam>
        /// <param name="variableName">Variable name to get value.</param>
        /// <returns>Converted value of specified key.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="variableName" /> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="variableName" /> presents empty string.
        /// </exception>
        [return: NotNullIfNotNull("defaultValue")]
        public static T? GetValueOrDefault<T>(string variableName, T? defaultValue)
            where T : IConvertible
        {
            variableName.ThrowIfNullOrEmpty(nameof(variableName));

            try
            {
                return GetValue<T>(variableName);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        /// <summary>
        /// Parses environment variable value and converts it to dictionary of key-value pairs.
        /// </summary>
        /// <param name="environmentVariableValue">Raw value of environment variable.</param>
        /// <returns>Dictionary with parsed values.</returns>
        /// <remarks>
        /// Each caller reads one key and cannot repair the variable. So a bad entry is only ignored,
        /// and its option gets the default value. The other options keep their values.
        /// </remarks>
        private static IReadOnlyDictionary<string, string> ParseEnvironmentVariableValue(
            string? environmentVariableValue)
        {
            var values = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(environmentVariableValue))
            {
                return values;
            }

            IReadOnlyList<string> entries = environmentVariableValue.Split(';', DefaultStringSplitOptions);
            for (int i = 0; i < entries.Count; ++i)
            {
                string entry = entries[i];
                int separatorIndex = entry.IndexOf('=');
                if (separatorIndex < 0 || string.IsNullOrWhiteSpace(entry[..separatorIndex]))
                {
                    // This text can be a part of a secret with a semicolon, so log only its position.
                    _logger.Warn($"Ignored entry {i + 1} of the '{EnvironmentVariableName}' variable: it has no key.");
                    continue;
                }

                string key = entry[..separatorIndex];
                string value = entry[(separatorIndex + 1)..];
                if (string.IsNullOrWhiteSpace(value))
                {
                    _logger.Warn($"Ignored '{key}' in the '{EnvironmentVariableName}' variable: it has no value.");
                }
                else if (!values.TryAdd(key, value))
                {
                    _logger.Warn($"Ignored a repeated '{key}' in the '{EnvironmentVariableName}' variable.");
                }
            }

            return values;
        }
    }
}
