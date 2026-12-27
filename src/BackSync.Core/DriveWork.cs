namespace BackSync.Core;

/// <summary>Asks Windows to let go of drives, and is told when somebody else does (A-WIN-1.P2).</summary>
public interface IDriveRemoval
{
    /// <summary>
    /// Windows wants to remove the drive with this root, and waits for the answer: when the event has been handled,
    /// BackSync must have closed everything on it. It is told only while the drive is watched.
    /// </summary>
    event Action<string>? Announced;

    /// <summary>The announced removal does not take place.</summary>
    event Action<string>? Cancelled;

    /// <summary>The roots that go away with this one, because they are on the same device.</summary>
    IReadOnlyList<string> PartitionsWith(string root);

    /// <summary>True only when Windows has confirmed that the drive can be unplugged.</summary>
    bool Eject(string root);

    /// <summary>
    /// Asks to be told about a removal until the result is disposed, or returns null when that is not possible. It may
    /// keep the drive open meanwhile.
    /// </summary>
    IDisposable? Watch(string root);
}

/// <summary>What came of asking for a drive to be let go.</summary>
public enum UnplugResult
{
    Released,

    /// <summary>Windows did not let go of it, because something is still open on it.</summary>
    InUse,

    /// <summary>BackSync itself has not ended its work on it, so Windows was not asked.</summary>
    InUseByBackSync,

    NotConnected,
}

/// <summary>Work that has files open on drives. While it goes on, the drives it uses are not ejected.</summary>
public sealed class DriveJob : IDisposable
{
    private readonly CancellationTokenSource _noNewFile = new();
    private readonly CancellationTokenSource _now = new();
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Action<DriveJob> _end;
    private readonly List<IDisposable> _watches = [];

    internal DriveJob(IReadOnlyList<string> roots, Action<DriveJob> end)
    {
        Roots = roots;
        _end = end;
    }

    /// <summary>The current file may be finished, and no other is started.</summary>
    public CancellationToken NoNewFile => _noNewFile.Token;

    /// <summary>The current file is given up too.</summary>
    public CancellationToken Now => _now.Token;

    /// <summary>Whether Windows asks BackSync before each of its drives is removed.</summary>
    internal bool HearsOfRemovals => _watches.Count == Roots.Count;

    internal IReadOnlyList<string> Roots { get; }

    internal Task Ended => _ended.Task;

    /// <summary>To be called when nothing is open on the drives any more.</summary>
    public void Dispose()
    {
        foreach (var watch in _watches)
        {
            watch.Dispose();
        }

        _watches.Clear();
        _end(this);
        _ended.TrySetResult();
    }

    internal void Keep(IDisposable watch) => _watches.Add(watch);

    internal void FinishFile() => _noNewFile.Cancel();

    internal void StopNow()
    {
        _noNewFile.Cancel();
        _now.Cancel();
    }
}

/// <summary>Knows what works on which drive, and ends it before a drive is let go (R-PLC-004). It may be called from any thread.</summary>
public sealed class DriveWork
{
    // C1: the current file may take this long. What is given up after that needs a moment to clean up.
    private static readonly TimeSpan ForTheFile = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ToCleanUp = TimeSpan.FromSeconds(10);

    // Windows, and the program with which the user removes the drive, wait for BackSync meanwhile.
    private static readonly TimeSpan ForWindows = TimeSpan.FromSeconds(5);

    private readonly DriveRegistry _drives;
    private readonly IDriveRemoval _removal;
    private readonly TimeProvider _time;
    private readonly Lock _unplugging = new();

    // Guards the two below; nothing that can take long is done with it.
    private readonly Lock _lock = new();
    private readonly List<DriveJob> _jobs = [];
    private IReadOnlyList<string> _closing = [];

    public DriveWork(DriveRegistry drives, IDriveRemoval removal, TimeProvider time)
    {
        _drives = drives;
        _removal = removal;
        _time = time;
        removal.Announced += EndFor;
        removal.Cancelled += drives.UseAgain;
    }

    /// <summary>
    /// Tells that work on these folders starts, or returns null when one of them is on a drive that is being let go or
    /// was, and has not arrived again (C5). Folders that are not on an external drive do not count.
    /// </summary>
    public DriveJob? Begin(params IReadOnlyList<string> folders)
    {
        var roots = _drives.Look().Select(m => m.Partition.Root)
            .Where(root => folders.Any(f => Partition.Below(root, f) is not null)).ToList();
        var job = new DriveJob(roots, End);
        lock (_lock)
        {
            if (folders.Any(IsRefused))
            {
                return null;
            }

            _jobs.Add(job);
        }

        foreach (var root in roots)
        {
            if (_removal.Watch(root) is { } watch)
            {
                job.Keep(watch);
            }
        }

        return job;
    }

    /// <summary>Whether no work can start on the folder now, because its drive is let go.</summary>
    public bool Refuses(string folder)
    {
        lock (_lock)
        {
            return IsRefused(folder);
        }
    }

    /// <summary>
    /// Ends the work on the drive, and asks Windows to let go of it (C1, C2). It can take 20 seconds and more, so it is
    /// not for the thread of the user interface.
    /// </summary>
    public UnplugResult Unplug(Guid driveId)
    {
        lock (_unplugging)
        {
            if (_drives.Find(driveId) is not { } root)
            {
                return UnplugResult.NotConnected;
            }

            IReadOnlyList<string> roots = [.. _removal.PartitionsWith(root).Append(root).Distinct(StringComparer.OrdinalIgnoreCase)];
            var jobs = Close(roots);
            try
            {
                if (!HaveEnded(jobs, ForTheFile))
                {
                    jobs.ForEach(j => j.StopNow());
                    if (!HaveEnded(jobs, ToCleanUp))
                    {
                        return UnplugResult.InUseByBackSync; // so Windows need not be asked
                    }
                }

                return _drives.LetGo(roots, () => _removal.Eject(root)) ? UnplugResult.Released : UnplugResult.InUse;
            }
            finally
            {
                Close([]);
            }
        }
    }

    /// <summary>Windows announces a removal (C4). There is no time to finish a file.</summary>
    private void EndFor(string root)
    {
        var started = _time.GetTimestamp();
        _drives.Hold(root);
        List<DriveJob> jobs;
        lock (_lock)
        {
            jobs = JobsOn([root]);
        }

        jobs.ForEach(j => j.StopNow());
        HaveEnded(jobs, ForWindows);
        _drives.WaitForLook(ForWindows - _time.GetElapsedTime(started));
    }

    /// <summary>From now on no work and no other file starts on these drives. Returns what is under way on them.</summary>
    private List<DriveJob> Close(IReadOnlyList<string> roots)
    {
        lock (_lock)
        {
            _closing = roots;
            var jobs = JobsOn(roots);
            jobs.ForEach(j => j.FinishFile()); // here, so that no file starts after the drive is refused
            return jobs;
        }
    }

    private bool IsRefused(string folder) =>
        _closing.Any(root => Partition.Below(root, folder) is not null) || _drives.IsHeld(folder);

    private List<DriveJob> JobsOn(IReadOnlyList<string> roots) =>
        [.. _jobs.Where(j => j.Roots.Any(r => roots.Contains(r, StringComparer.OrdinalIgnoreCase)))];

    private bool HaveEnded(List<DriveJob> jobs, TimeSpan limit)
    {
        try
        {
            Task.WhenAll(jobs.Select(j => j.Ended)).WaitAsync(limit, _time).GetAwaiter().GetResult();
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private void End(DriveJob job)
    {
        lock (_lock)
        {
            _jobs.Remove(job);
        }
    }
}
