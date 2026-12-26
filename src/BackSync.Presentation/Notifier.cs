namespace BackSync.Presentation;

/// <summary>
/// Tells the user beside the clock, one thing after the other (R-UI-002.C3, C4). Windows does not say which
/// notification was clicked, so the next one waits until the one before has had its time.
/// </summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class Notifier : IDisposable
{
    public static readonly TimeSpan Apart = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SameAgain = TimeSpan.FromDays(1);

    private readonly TimeProvider _time;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly ITimer _next;
    private readonly Queue<Notification> _waiting = [];
    private readonly Dictionary<object, DateTimeOffset> _told = [];
    private Notification? _shown;
    private bool _isBusy;

    public Notifier(TimeProvider time)
    {
        _time = time;
        _next = time.CreateTimer(_ => OnNext(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>To be shown now.</summary>
    public event EventHandler<Notification>? Due;

    /// <summary>The user has clicked it, and what it is about is to be opened.</summary>
    public event EventHandler<Notification>? Opened;

    /// <param name="keys">What it is about. When all of it was told within a day, it is not told again (UXR-GEN-004.C2).</param>
    public void Tell(Notification notification, params IReadOnlyCollection<object> keys)
    {
        var now = _time.GetUtcNow();
        if (keys.Count > 0 && keys.All(k => _told.TryGetValue(k, out var last) && now - last < SameAgain))
        {
            return;
        }

        foreach (var key in keys)
        {
            _told[key] = now;
        }

        _waiting.Enqueue(notification);
        if (!_isBusy)
        {
            ShowNext();
        }
    }

    /// <summary>It was answered: when it comes up again it is a new question, and is told at once.</summary>
    public void Forget(object key) => _told.Remove(key);

    /// <summary>The notification that is shown was clicked.</summary>
    public void Click()
    {
        if (_shown is { } shown)
        {
            Opened?.Invoke(this, shown);
        }
    }

    public void Dispose() => _next.Dispose();

    private void OnNext()
    {
        if (_context is null)
        {
            ShowNext();
        }
        else
        {
            _context.Post(_ => ShowNext(), null);
        }
    }

    private void ShowNext()
    {
        _isBusy = _waiting.TryDequeue(out var next);
        if (next is not null)
        {
            _shown = next;
            _next.Change(Apart, Timeout.InfiniteTimeSpan);
            Due?.Invoke(this, next);
        }
    }
}
