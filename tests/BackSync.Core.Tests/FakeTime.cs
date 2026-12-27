namespace BackSync.Core.Tests;

/// <summary>A clock that moves only when it is told to, and then calls the timers that are due, in order.</summary>
internal sealed class FakeTime(DateTimeOffset start) : TimeProvider
{
    private readonly List<Timer> _timers = [];
    private int _made;
    private DateTimeOffset _now = start;

    /// <summary>How often a timer was called.</summary>
    public int Calls { get; private set; }

    public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Utc;

    public override TimeZoneInfo LocalTimeZone => Zone;

    public override DateTimeOffset GetUtcNow() => _now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, () => callback(state));
        timer.Change(dueTime, period);
        lock (_timers)
        {
            _timers.Add(timer);
            _made++;
            Monitor.PulseAll(_timers);
        }

        return timer;
    }

    /// <summary>Forgets the timers made so far, for <see cref="WaitForTimer"/>.</summary>
    public void ForgetTimers()
    {
        lock (_timers)
        {
            _made = 0;
        }
    }

    /// <summary>Waits until another thread has made a timer, so that moving the clock reaches it.</summary>
    public void WaitForTimer()
    {
        lock (_timers)
        {
            while (_made == 0)
            {
                Assert.True(Monitor.Wait(_timers, TimeSpan.FromSeconds(30)));
            }

            _made--;
        }
    }

    /// <summary>The clock is set to another time. What is left of the timers stays as it is.</summary>
    public void Set(DateTimeOffset now)
    {
        lock (_timers)
        {
            _timers.ForEach(t => t.Move(now - _now));
        }

        _now = now;
    }

    public void Advance(TimeSpan by)
    {
        var end = _now + by;
        while (Next(end) is { } next)
        {
            _now = next.Due!.Value > _now ? next.Due.Value : _now;
            Calls++;
            next.Call();
        }

        _now = end;
    }

    private Timer? Next(DateTimeOffset end)
    {
        lock (_timers)
        {
            return _timers.Where(t => t.Due <= end).MinBy(t => t.Due);
        }
    }

    private sealed class Timer(FakeTime time, Action call) : ITimer
    {
        private TimeSpan _period;

        public DateTimeOffset? Due { get; private set; }

        public void Call()
        {
            Due = _period == Timeout.InfiniteTimeSpan ? null : Due + _period;
            call();
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            Due = dueTime == Timeout.InfiniteTimeSpan ? null : time._now + dueTime;
            _period = period;
            return true;
        }

        public void Move(TimeSpan by) => Due += by;

        public void Dispose() => Due = null;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
