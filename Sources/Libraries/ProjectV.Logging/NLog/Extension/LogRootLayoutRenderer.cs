using System;
using System.Text;
using NLog.Config;
using NLog.LayoutRenderers;

namespace NLog.Extension
{
    /// <summary>
    /// Selects the log root before NLog creates the directory on the first write.
    /// </summary>
    [LayoutRenderer("projectv-log-root")]
    [ThreadAgnostic]
    public sealed class LogRootLayoutRenderer : LayoutRenderer
    {
        private readonly string _root = OperatingSystem.IsLinux()
            ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify)
            : Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

        /// <inheritdoc />
        protected override void Append(StringBuilder builder, LogEventInfo logEvent)
        {
            builder.Append(_root);
        }
    }
}
