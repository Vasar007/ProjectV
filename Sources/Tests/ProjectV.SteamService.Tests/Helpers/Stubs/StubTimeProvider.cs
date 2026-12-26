using System;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectV.SteamService.Tests.Helpers.Stubs
{
    internal sealed class StubTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        private RefreshTimer? _timer;

        public StubTimeProvider()
        {
        }

        public void Advance(TimeSpan time)
        {
            _now += time;
            _timer?.FireIfDue(_now);
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan || _timer is { Active: true })
            {
                throw new NotSupportedException("The catalog uses one refresh deadline at a time.");
            }

            _timer = new RefreshTimer(_now + dueTime, callback, state);
            return _timer;
        }

        private sealed class RefreshTimer : ITimer
        {
            private readonly DateTimeOffset _deadline;
            private readonly TimerCallback _callback;
            private readonly object? _state;
            private int _active = 1;

            public bool Active => Volatile.Read(ref _active) != 0;

            public RefreshTimer(DateTimeOffset deadline, TimerCallback callback, object? state)
            {
                _deadline = deadline;
                _callback = callback;
                _state = state;
            }

            public void FireIfDue(DateTimeOffset now)
            {
                if (now >= _deadline && Interlocked.Exchange(ref _active, 0) != 0)
                {
                    _callback(_state);
                }
            }

            public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();

            public void Dispose() => Interlocked.Exchange(ref _active, 0);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
