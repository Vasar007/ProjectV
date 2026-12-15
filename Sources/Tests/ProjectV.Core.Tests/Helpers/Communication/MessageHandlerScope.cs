using System;
using System.Reflection;
using ProjectV.Communication;

namespace ProjectV.Core.Tests.Helpers.Communication
{
    internal sealed class MessageHandlerScope : IDisposable
    {
        // The public setter rejects null, but the original handler can be null.
        private static readonly PropertyInfo Handler = typeof(GlobalMessageHandler).GetProperty(
            "MessageHandler",
            BindingFlags.Static | BindingFlags.NonPublic
        )!;

        private readonly object? _previous = Handler.GetValue(null);

        public MessageHandlerScope(IMessageHandler handler)
        {
            GlobalMessageHandler.SetMessageHangler(handler);
        }

        public void Dispose()
        {
            Handler.SetValue(null, _previous);
        }
    }
}
