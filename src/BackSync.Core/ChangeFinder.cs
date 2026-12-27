using System.Collections.Concurrent;

namespace BackSync.Core;

/// <summary>
/// Knows when an automatic task has a reason to run (R-SCN-002): notices for speed, and full scans for certainty. A
/// notice only makes it look; every run scans both sides and decides from that.
/// </summary>
/// <remarks>
/// What it is told is put in a queue and handled on the thread of a timer, so telling it never waits. Only
/// <see cref="Begun"/> does its work at once. It may be called from any thread.
/// </remarks>
public sealed class ChangeFinder : IDisposable
{
    // C2, and how long a file that never rests may hold up the others.
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LongestRest = TimeSpan.FromSeconds(30);

    // A file that is written without a break is looked at only this often.
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromSeconds(1);

    // C4, C5.
    private static readonly TimeSpan OnNetwork = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan Elsewhere = TimeSpan.FromHours(6);
    private const int TimesTheScan = 10;

    // For a drive that is being let go, and a run that could not start.
    private static readonly TimeSpan ToTryAgain = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan WhileBusy = TimeSpan.FromMilliseconds(200);

    // What fails again and again gets a longer pause each time.
    private static readonly TimeSpan PauseStep = TimeSpan.FromMinutes(1);
    private const int LongestPause = 15; // steps

    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly IScanner _scanner;
    private volatile LeaveOutRules _leaveOut; // read with the tasks; a hint is not worth a look into the store
    private readonly IFolderNotices _notices;
    private readonly TimeProvider _time;
    private readonly ITimer _timer;
    private readonly ConcurrentQueue<Action> _told = [];

    // By place. Closing one needs no lock: Windows waits for it when a drive is to be removed.
    private readonly ConcurrentDictionary<Guid, Watch> _watches = [];
    private volatile bool _isRunning;

    // Guards the two below, also while files are looked at.
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, LinkState> _links = [];
    private readonly Dictionary<Guid, int> _lost = []; // by place: how often in a row a watch was lost soon

    public ChangeFinder(
        IStore store, PlaceRegistry places, DriveWork work, IScanner scanner, IFolderNotices notices, TimeProvider time)
    {
        _store = store;
        _places = places;
        _work = work;
        _scanner = scanner;
        _leaveOut = scanner.LeaveOut;
        _notices = notices;
        _time = time;
        _timer = time.CreateTimer(_ => Look(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    /// A run of this link is needed, and its places are there. It is told once until the run has begun, and again only
    /// when none has by the time of the next full scan.
    /// </summary>
    public event Action<Guid>? Due;

    /// <summary>Something could not be looked at. It is tried again.</summary>
    public event Action<Exception>? Failed;

    /// <summary>From now on it watches and asks for runs; first for one of every link of an automatic task (C3).</summary>
    public void Start()
    {
        _isRunning = true;
        _places.Changed += OnPlaceChanged;
        Read();
    }

    /// <summary>To be called when a task was made, changed, removed or paused, or all were. A link that is new to it gets a full scan (C3).</summary>
    public void Read() => Tell(ReadTasks);

    /// <summary>To be called when the computer wakes up: whatever was noticed before, everything is scanned (C3).</summary>
    public void AfterSleep() => Tell(() =>
    {
        foreach (var place in _watches.Keys)
        {
            Close(place);
        }

        foreach (var link in _links.Values)
        {
            Need(link);
        }
    });

    /// <summary>
    /// A run of the link begins, and has read nothing yet. Its folders are watched from now on, so that nothing is missed
    /// between the scan and the watch (C6).
    /// </summary>
    public void Begun(Guid linkId)
    {
        if (!_isRunning)
        {
            return;
        }

        lock (_lock)
        {
            HandleTold();
            ReadTasks();
            if (!_links.TryGetValue(linkId, out var link))
            {
                return;
            }

            link.IsRunning = true;
            (link.IsDue, link.IsTold) = (false, false);
            link.Begun = Now;
            link.RestsSince = null; // the scan sees what has come to rest
            foreach (var place in link.Watched)
            {
                Open(place);
            }

            _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan); // for the other links
        }
    }

    /// <summary>A run of the link has scanned both sides, which took this long (C4).</summary>
    public void Scanned(Guid linkId, TimeSpan duration) => Tell(() =>
    {
        if (_links.TryGetValue(linkId, out var link))
        {
            link.ScanTime = duration;
        }
    });

    /// <summary>A run of the link has ended, or could not begin.</summary>
    /// <param name="result">Null when an error ended it.</param>
    public void Ended(Guid linkId, RunResult? result) => Tell(() =>
    {
        if (!_links.TryGetValue(linkId, out var link))
        {
            return;
        }

        link.IsRunning = false;
        if (result is { Outcome: RunOutcome.NotStarted } or { Outcome: RunOutcome.Stopped, Away.Count: > 0 })
        {
            Need(link, ToTryAgain);
        }
        else if (result is null or { Outcome: RunOutcome.Failed, MissingBytes: 0 })
        {
            Need(link, PauseAfter(++link.Failures));
        }
        else
        {
            link.Failures = 0;
            if (link.IsTold)
            {
                (link.IsDue, link.Begun) = (false, Now); // the user stopped it before it began
            }
        }
    });

    public void Dispose()
    {
        _isRunning = false;
        _places.Changed -= OnPlaceChanged;
        _timer.Dispose();
        foreach (var watch in _watches.Values)
        {
            watch.Dispose();
        }
    }

    private DateTimeOffset Now => _time.GetUtcNow();

    private void Tell(Action what)
    {
        if (_isRunning)
        {
            _told.Enqueue(what);
            _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnPlaceChanged(Guid place) => Tell(() =>
    {
        // Also when it is there again already: a watch from before may have died with the old connection.
        Close(place);
        var isThere = IsThere(place);
        foreach (var link in _links.Values.Where(l => l.Places.Contains(place)))
        {
            foreach (var hint in link.Hints.Keys.Where(h => h.Place == place).ToList())
            {
                link.Hints.Remove(hint);
            }

            if (isThere)
            {
                Need(link);
            }
        }
    });

    /// <summary>On the thread of the timer: handles what was told, looks at files, and tells which links are due.</summary>
    private void Look()
    {
        // A look can hang on a network; the notices that arrive meanwhile must not each keep a thread waiting.
        if (!_lock.TryEnter())
        {
            _timer.Change(WhileBusy, Timeout.InfiniteTimeSpan);
            return;
        }

        try
        {
            List<Guid> due;
            try
            {
                due = FindDue();
            }
            finally
            {
                _lock.Exit();
            }

            due.ForEach(link => Due?.Invoke(link));
        }
        catch (Exception e)
        {
            // On this thread it would end the app. What was told is not known any more, so the tasks are read again.
            _told.Enqueue(ReadTasks);
            _timer.Change(ToTryAgain, Timeout.InfiniteTimeSpan);
            Failed?.Invoke(e);
        }
    }

    /// <summary>To be called with _lock, like all that follows.</summary>
    private List<Guid> FindDue()
    {
        var due = new List<Guid>();
        if (!_isRunning)
        {
            return due;
        }

        HandleTold();
        foreach (var link in _links.Values.Where(l => !l.IsRunning))
        {
            LookAtHints(link);
            if (IsDueNow(link))
            {
                (link.IsTold, link.NotBefore) = (true, Now + Interval(link));
                due.Add(link.Id);
            }
        }

        WakeUp();
        return due;
    }

    private void HandleTold()
    {
        while (_told.TryDequeue(out var told))
        {
            told();
        }
    }

    private void ReadTasks()
    {
        var onNetwork = _store.GetPlaces().Where(p => p.Kind == PlaceKind.Network).Select(p => p.Id).ToHashSet();
        var isPaused = _store.GetSettings().IsPaused;
        var links = _store.GetTasks()
            .Where(t => !isPaused && t is { Mode: TaskMode.Automatic, Paused: false, Purpose: not TaskPurpose.Checkpoint })
            .SelectMany(t => t.Links.Select(l => new LinkState(
                l.Id, t.SourceId, l.DestinationId, t.Purpose == TaskPurpose.Same,
                onNetwork.Contains(t.SourceId) || onNetwork.Contains(l.DestinationId))))
            .ToDictionary(l => l.Id);
        foreach (var gone in _links.Values.Where(l => !links.TryGetValue(l.Id, out var now) || !now.IsLike(l)).ToList())
        {
            _links.Remove(gone.Id);
        }

        // Nobody told of what was left out until now, so every folder has to be read.
        var leaveOut = _scanner.LeaveOut;
        var isChanged = !leaveOut.Equals(_leaveOut);
        _leaveOut = leaveOut;
        foreach (var link in links.Values.Where(l => _links.TryAdd(l.Id, l) || isChanged))
        {
            Need(_links[link.Id]);
        }

        foreach (var place in _watches.Keys.Except(_links.Values.SelectMany(l => l.Watched)).ToList())
        {
            Close(place);
        }
    }

    private void Need(LinkState link, TimeSpan pause = default)
    {
        if (!link.IsDue)
        {
            (link.IsDue, link.IsTold, link.NotBefore) = (true, false, Now + pause);
        }
        else if (link.IsTold && pause > TimeSpan.Zero)
        {
            (link.IsTold, link.NotBefore) = (false, Now + pause); // the run that was asked for came to nothing
        }
    }

    private bool IsDueNow(LinkState link)
    {
        if (Now >= link.Begun + Interval(link)
            || (link.RestsSince is { } since && (link.Hints.Count == 0 || Now >= since + LongestRest)))
        {
            Need(link);
        }

        return link.IsDue && Now >= link.NotBefore && link.Places.All(IsThere) && !IsRefused(link);
    }

    private bool IsThere(Guid place) => _places.Last(place) is { State: PlaceState.Present, Path: not null };

    private bool IsRefused(LinkState link) => link.Places.Any(p => _places.Last(p)?.Path is { } folder && _work.Refuses(folder));

    /// <summary>How long after the start of a full scan the next one starts.</summary>
    private static TimeSpan Interval(LinkState link)
    {
        var tenTimes = link.ScanTime * TimesTheScan;
        return !link.IsOnNetwork ? Elsewhere : tenTimes > OnNetwork ? tenTimes : OnNetwork;
    }

    private static TimeSpan PauseAfter(int failures) => PauseStep * Math.Min(failures, LongestPause);

    /// <summary>Sets the timer to the next moment at which something can be due.</summary>
    private void WakeUp()
    {
        var next = DateTimeOffset.MaxValue;
        foreach (var link in _links.Values.Where(l => !l.IsRunning))
        {
            foreach (var hint in link.Hints.Values)
            {
                Earlier(hint.NextLook);
            }

            if (!link.IsDue && link.RestsSince is { } since)
            {
                Earlier(since + LongestRest);
            }

            // While a place is away nothing is due; the registry tells when it is there again.
            if (!link.Places.All(IsThere))
            {
                continue;
            }

            Earlier(!link.IsDue ? link.Begun + Interval(link) : link.NotBefore > Now ? link.NotBefore : Now + ToTryAgain);
        }

        if (next < DateTimeOffset.MaxValue)
        {
            _timer.Change(next > Now ? next - Now : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }

        if (!_told.IsEmpty)
        {
            _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan); // told meanwhile, and the timer was set anew
        }

        void Earlier(DateTimeOffset at) => next = at < next ? at : next;
    }

    /// <summary>Looks at the files that were noticed, until their size and time stay the same (C2).</summary>
    private void LookAtHints(LinkState link)
    {
        Dictionary<string, BaselineEntry>? baseline = null;
        foreach (var (key, hint) in link.Hints.Where(h => Now >= h.Value.NextLook).ToList())
        {
            if (_places.Last(key.Place)?.Path is not { } folder)
            {
                link.Hints.Remove(key);
                continue;
            }

            var found = Find(folder, key.Path);
            if (hint.Found is null || hint.Found != found)
            {
                (hint.Found, hint.Since) = (found, Now);
            }

            if (Now < hint.Since + Rest)
            {
                hint.NextLook = hint.Since + Rest;
                hint.LastLook = Now;
                continue;
            }

            baseline ??= _store.GetBaseline(link.Id).ToDictionary(e => e.Path, PathNames.Comparer);
            link.Hints.Remove(key);
            if (IsNews(found, hint.IsNamed, baseline.GetValueOrDefault(key.Path), key.Place == link.Source ? Side.A : Side.B))
            {
                link.RestsSince ??= Now;
            }
        }
    }

    private Found Find(string folder, string path)
    {
        try
        {
            return new Found(true, _scanner.Find(folder, path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new Found(false, null); // the scan finds out
        }
    }

    /// <summary>
    /// Whether a run may find something to do. What is as both sides last agreed on is mostly what BackSync has just
    /// written itself. In a folder that got its name now anything can be, because Windows tells only about the folder.
    /// </summary>
    private static bool IsNews(Found found, bool isNamed, BaselineEntry? known, Side side) => found switch
    {
        { IsKnown: false } => true,
        { Entry: null } => known is not null,
        { Entry.IsFolder: true } => isNamed || known is { IsFolder: false },
        { Entry: { } file } => known is null or { IsFolder: true } or { BroughtBack: not null } || !(side == Side.A
            ? SyncPlanner.IsSame(file, known.SizeA, known.TimeAUtc)
            : SyncPlanner.IsSame(file, known.SizeB, known.TimeBUtc)),
    };

    /// <summary>
    /// Watches the place unless it is watched. When that is not possible the full scans find its changes, and it is tried
    /// again with the next one.
    /// </summary>
    private void Open(Guid place)
    {
        if (_watches.ContainsKey(place) || _places.Last(place)?.Path is not { } folder || _work.Begin(folder) is not { } job)
        {
            return;
        }

        // Without a word from Windows the watch would keep the drive from being removed (R-PLC-004.C9).
        if (!job.HearsOfRemovals)
        {
            job.Dispose();
            return;
        }

        var watch = new Watch(job, Now);
        try
        {
            watch.Keep(_notices.Watch(folder, n => OnNotice(place, watch, n), () => Tell(() => OnLost(place, watch))));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            watch.Dispose();
            return;
        }

        _watches[place] = watch;

        // On the thread that lets go of the drive, and at once when that has begun meanwhile.
        job.NoNewFile.Register(() =>
        {
            watch.Dispose();
            Tell(() => OnLetGo(place, watch));
        });
        if (!_isRunning)
        {
            watch.Dispose();
        }
    }

    private void Close(Guid place)
    {
        if (_watches.TryRemove(place, out var watch))
        {
            watch.Dispose();
        }
    }

    private bool IsCurrent(Guid place, Watch watch) => _watches.TryGetValue(place, out var now) && now == watch;

    private void OnNotice(Guid place, Watch watch, FolderNotice notice)
    {
        if (!_leaveOut.LeavesOut(notice.Path))
        {
            Tell(() => Take(place, watch, notice));
        }
    }

    private void Take(Guid place, Watch watch, FolderNotice notice)
    {
        if (!IsCurrent(place, watch))
        {
            return;
        }

        foreach (var link in _links.Values.Where(l => l.Watched.Contains(place)))
        {
            if (!link.Hints.TryGetValue((place, notice.Path), out var hint))
            {
                link.Hints.Add((place, notice.Path), hint = new Hint());
            }

            hint.IsNamed |= notice.IsNamed;
            var next = hint.LastLook + BetweenLooks;
            hint.NextLook = next > Now ? next : Now;
        }
    }

    private void OnLost(Guid place, Watch watch)
    {
        if (!IsCurrent(place, watch))
        {
            return;
        }

        Close(place);
        _lost[place] = Now - watch.Since < PauseStep ? _lost.GetValueOrDefault(place) + 1 : 0;
        NeedAll(place, PauseAfter(_lost[place]));
    }

    private void OnLetGo(Guid place, Watch watch)
    {
        if (IsCurrent(place, watch))
        {
            Close(place);
            NeedAll(place, default); // told only when the drive can be used again
        }
    }

    private void NeedAll(Guid place, TimeSpan pause)
    {
        foreach (var link in _links.Values.Where(l => l.Watched.Contains(place)))
        {
            Need(link, pause);
        }
    }

    /// <summary>A folder that is watched. It is work on its drive, so it ends before the drive is let go.</summary>
    private sealed class Watch(DriveJob job, DateTimeOffset since) : IDisposable
    {
        private IDisposable? _notices;
        private int _isClosed;

        public DateTimeOffset Since => since;

        public void Keep(IDisposable notices) => _notices = notices;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _isClosed, 1) == 0)
            {
                _notices?.Dispose();
                job.Dispose();
            }
        }
    }

    /// <param name="IsKnown">Whether it could be looked at.</param>
    private sealed record Found(bool IsKnown, FileEntry? Entry);

    /// <summary>A path about which there was a notice, and which may still be changing.</summary>
    private sealed class Hint
    {
        public bool IsNamed { get; set; }

        public Found? Found { get; set; }

        public DateTimeOffset Since { get; set; }

        public DateTimeOffset LastLook { get; set; }

        public DateTimeOffset NextLook { get; set; }
    }

    private sealed class LinkState(Guid id, Guid source, Guid destination, bool isSame, bool isOnNetwork)
    {
        public Guid Id => id;

        public Guid Source => source;

        public bool IsOnNetwork => isOnNetwork;

        public Guid[] Places { get; } = [source, destination];

        /// <summary>The places whose changes matter (C1).</summary>
        public Guid[] Watched { get; } = isSame ? [source, destination] : [source];

        public Dictionary<(Guid Place, string Path), Hint> Hints { get; } = [];

        /// <summary>Since when something waits that has come to rest.</summary>
        public DateTimeOffset? RestsSince { get; set; }

        public bool IsRunning { get; set; }

        public bool IsDue { get; set; }

        /// <summary>Whether that was told, and no run has begun since.</summary>
        public bool IsTold { get; set; }

        /// <summary>When it is told, or told again.</summary>
        public DateTimeOffset NotBefore { get; set; }

        /// <summary>When the last run began.</summary>
        public DateTimeOffset Begun { get; set; }

        /// <summary>How long the last complete scan took.</summary>
        public TimeSpan ScanTime { get; set; }

        /// <summary>How many runs in a row were ended by an error.</summary>
        public int Failures { get; set; }

        public bool IsLike(LinkState other) =>
            Places.SequenceEqual(other.Places) && Watched.SequenceEqual(other.Watched) && isOnNetwork == other.IsOnNetwork;
    }
}
