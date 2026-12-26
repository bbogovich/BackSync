namespace BackSync.Core;

/// <summary>
/// Runs again after 1, 5 and 15 minutes while files are in use by other programs (R-CPY-001.C4). The times count
/// from the end of the run that found them; one that passes during a run is made up for right after it.
/// </summary>
public sealed class InUseRetries : IDisposable
{
    private static readonly TimeSpan[] Times = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];

    private readonly TimeProvider _time;
    private readonly ITimer _timer;
    private DateTimeOffset _start;
    private int _used;

    /// <param name="runAgain">Starts a run; it is called on a thread of the timer.</param>
    public InUseRetries(TimeProvider time, Action runAgain)
    {
        _time = time;
        _timer = time.CreateTimer(_ => runAgain(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Whether another try is to come.</summary>
    public bool IsWaiting { get; private set; }

    /// <summary>Somebody asked for a run: the times start anew after it.</summary>
    public void RunRequested()
    {
        _used = 0;
        Wait(null);
    }

    /// <summary>A run has ended, whoever started it; null when it failed.</summary>
    public void RunEnded(RunResult? result)
    {
        if (result is null || result.Skipped.All(s => s.Reason != SkipReason.InUse))
        {
            RunRequested();
            return;
        }

        var now = _time.GetUtcNow();
        if (_used == 0)
        {
            _start = now;
        }

        if (_used == Times.Length)
        {
            Wait(null);
            return;
        }

        var left = _start + Times[_used++] - now;
        Wait(left > TimeSpan.Zero ? left : TimeSpan.Zero);
    }

    public void Dispose() => _timer.Dispose();

    private void Wait(TimeSpan? time)
    {
        IsWaiting = time is not null;
        _timer.Change(time ?? Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }
}
