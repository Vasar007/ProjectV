using System;

namespace ProjectV.SteamService.Tests.Helpers.Stubs
{
    internal sealed class StubTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public StubTimeProvider()
        {
        }

        public void Advance(TimeSpan time)
        {
            _now += time;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}
