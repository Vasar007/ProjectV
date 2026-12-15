using System;
using ProjectV.Communication;

namespace ProjectV.Core.Tests.Helpers.Stubs.Communication
{
    internal sealed class StubMessageHandler : IMessageHandler
    {
        public string GetMessage()
        {
            throw new NotSupportedException();
        }

        public void OutputMessage(string message)
        {
        }
    }
}
