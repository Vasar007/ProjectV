using System.Threading.Tasks;
using NLog;
using NLog.Extension;
using NLog.Layouts;

namespace ProjectV.Core.Tests.Helpers.Logging
{
    /// <summary>
    /// Renders one event completely on another thread while the first event is in progress.
    /// </summary>
    internal sealed class OverlappingRender
    {
        private readonly ReplaceNewLinesFormatWrapperLayoutRenderer _renderer;
        private readonly LogEventInfo _first;
        private readonly LogEventInfo _second;
        private string _secondText = string.Empty;

        public OverlappingRender(LogEventInfo first, LogEventInfo second)
        {
            _first = first;
            _second = second;
            _renderer = new ReplaceNewLinesFormatWrapperLayoutRenderer
            {
                Replacement = Layout.FromMethod(logEvent => $"[{logEvent.LoggerName}] "),
                Inner = Layout.FromMethod(RenderMessage),
            };
        }

        public OverlappingRenderResult Run()
        {
            string firstText = _renderer.Render(_first);
            return new OverlappingRenderResult(firstText, _secondText);
        }

        private string RenderMessage(LogEventInfo logEvent)
        {
            if (ReferenceEquals(logEvent, _first))
            {
                _secondText = Task.Run(() => _renderer.Render(_second)).GetAwaiter().GetResult();
            }

            return logEvent.Message;
        }
    }
}
