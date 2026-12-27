namespace BackSync.Core;

/// <summary>Passes progress on, and tells it again every second while nothing new comes (R-RUN-002.C7).</summary>
internal sealed class Heartbeat : IProgress<RunProgress>, IDisposable
{
    private static readonly TimeSpan Beat = TimeSpan.FromSeconds(1);

    private readonly IProgress<RunProgress> _to;
    private readonly ITimer _timer;
    private readonly Lock _lock = new();
    private RunProgress? _last;
    private bool _hasEnded;

    public Heartbeat(IProgress<RunProgress> to, TimeProvider time)
    {
        _to = to;
        _timer = time.CreateTimer(_ => Tell(_last), null, Beat, Beat);
    }

    public void Report(RunProgress value) => Tell(value);

    public void Dispose()
    {
        lock (_lock)
        {
            _hasEnded = true;
        }

        _timer.Dispose();
    }

    private void Tell(RunProgress? value)
    {
        // In order, and nothing after the end: a late step would show a run that is over.
        lock (_lock)
        {
            if (value is { } progress && !_hasEnded)
            {
                _last = progress;
                _to.Report(progress);
            }
        }
    }
}
