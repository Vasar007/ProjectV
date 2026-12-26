using System;
using NLog.Config;
using NLog.LayoutRenderers;
using NLog.LayoutRenderers.Wrappers;
using NLog.Layouts;

namespace NLog.Extension
{
    /// <remarks>
    /// <see href="https://stackoverflow.com/questions/34333794/print-a-multi-line-message-with-nlog" />
    /// </remarks>
    [LayoutRenderer("replace-newlines-withlayout")]
    [ThreadAgnostic]
    public sealed class ReplaceNewLinesFormatWrapperLayoutRenderer : WrapperLayoutRendererBase
    {
        // Changed from
        // public string Replacement { get; set; }
        public Layout Replacement { get; set; }


        public ReplaceNewLinesFormatWrapperLayoutRenderer()
        {
            // Changed from
            // Replacement = " ";
            Replacement = Layout.FromString(" ");
        }

        // Several threads share this renderer, so keep the rendered replacement out of its fields.
        protected override string Transform(LogEventInfo logEvent, string text)
        {
            return text.Replace(Environment.NewLine, Replacement.Render(logEvent));
        }

        // The base class requires this overload, but it calls the one with the event.
        protected override string Transform(string text)
        {
            return text;
        }
    }
}
