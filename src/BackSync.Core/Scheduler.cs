namespace BackSync.Core;

/// <summary>Leave to run one link. The places it uses are kept free for it until it ends.</summary>
public sealed class Turn : IDisposable
{
    private readonly Scheduler _scheduler;
    private readonly CancellationTokenSource _giveWay = new();

    internal Turn(Scheduler scheduler, LinkUse use, bool isAutomatic, bool hasArrived, bool isRetry)
    {
        _scheduler = scheduler;
        (Use, IsAutomatic, HasArrived, IsRetry) = (use, isAutomatic, hasArrived, isRetry);
    }

    public Guid TaskId => Use.Task;

    public Guid LinkId => Use.Link;

    /// <summary>Whether nobody asked for this run.</summary>
    public bool IsAutomatic { get; }

    /// <summary>Whether one of its places has just come back.</summary>
    public bool HasArrived { get; }

    internal LinkUse Use { get; }

    /// <summary>Whether it is the rest of an earlier run.</summary>
    public bool IsRetry { get; }

    /// <summary>
    /// Cancelled when something waits only for this one to end. It is told to a check of a drive alone (R-HLT-003.C7),
    /// which then ends its turn and asks for another.
    /// </summary>
    internal CancellationToken GiveWay => _giveWay.Token;

    internal void AskForWay() => _giveWay.Cancel();

    /// <summary>Whether a copy of this size has to wait for mains power. The link is run again by itself then.</summary>
    public bool PutsOff(long size) => IsAutomatic && size > Scheduler.LargeCopy && _scheduler.PutsOff(this);

    /// <summary>Ends it. To be called once the run no longer uses its places; again it does nothing.</summary>
    public void Dispose() => _scheduler.End(this);
}

/// <summary>What a run of a link touches, and what decides on its place in the order.</summary>
internal sealed record LinkUse(
    Guid Task, Guid Link, TaskPurpose Purpose, IReadOnlySet<string> Shared, IReadOnlyList<string> Read, IReadOnlyList<string> Written)
{
    /// <summary>Whether it ends its turn when something else waits for it.</summary>
    public bool GivesWay { get; init; }

    /// <summary>
    /// Two runs of one task, on one drive or one network computer never go on together (R-RUN-002.C3), nor two of which
    /// one writes where the other reads: so a backup has what "the same" brought before it (V1).
    /// </summary>
    public bool Excludes(LinkUse other) =>
        Task == other.Task || Shared.Overlaps(other.Shared) || Written.Any(other.Uses) || other.Written.Any(Uses);

    /// <summary>
    /// Whether it is a checkpoint that other tasks bring up to date first (R-CHK-002.C4). They need not wait for it in
    /// turn: it can take hours.
    /// </summary>
    public bool Follows(LinkUse other) =>
        Purpose == TaskPurpose.Checkpoint && other.Purpose != TaskPurpose.Checkpoint && Read.Any(other.Uses);

    private bool Uses(string folder) =>
        Read.Concat(Written).Any(f => Partition.Below(f, folder) is not null || Partition.Below(folder, f) is not null);
}

/// <summary>
/// Decides which link runs next (A-RUN-1): what the user asked for first, then what is due by itself, "the same" before
/// backups before checkpoints (R-RUN-002). It only gives leave; the run itself decides nothing about other runs.
/// </summary>
/// <remarks>It may be called from any thread.</remarks>
public sealed partial class Scheduler : IDisposable
{
    /// <summary>A copy that is larger waits while the battery is low (R-RUN-001.C6).</summary>
    public const long LargeCopy = 100L * 1024 * 1024;

    private const int LowBattery = 20; // percent

    // Places that come back together are all known then, so that the order is right. Within the 10 seconds of C4.
    private static readonly TimeSpan ToSettle = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ToTryAgain = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LongPause = TimeSpan.FromHours(24);

    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly IPower _power;
    private readonly TimeProvider _time;
    private readonly ChangeFinder? _finder;
    private readonly ITimer _timer;

    // Guards all that follows.
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Due> _due = []; // by link
    private readonly List<Asked> _asked = []; // in the order of asking
    private readonly List<Turn> _running = [];
    private readonly HashSet<Guid> _arrived = []; // links of which a place came back since their last run
    private readonly Dictionary<Guid, bool> _putOff = []; // links with files that wait for mains power, and whether their run was a retry
    private Func<Turn, Task<bool>>? _start;
    private int _holds;
    private bool _isAwake;
    private bool _isDisposed;

    /// <param name="finder">Tells which links are due, and is told of those that cannot run now.</param>
    public Scheduler(
        IStore store, PlaceRegistry places, DriveWork work, IPower power, TimeProvider time, ChangeFinder? finder = null)
    {
        (_store, _places, _work, _power, _time, _finder) = (store, places, work, power, time, finder);
        _timer = time.CreateTimer(_ => Look(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _finder?.Due += Need;
        _places.Changed += OnPlaceChanged;
        _power.Changed += OnPowerChanged;
    }

    /// <summary>Everything has been paused for a day (C6). It is told once for each pause, also over a restart.</summary>
    public event Action? PausedLong;

    /// <summary>Something went wrong on the thread of the timer. It is tried again.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Whether "Pause everything" holds back the runs that nobody asked for.</summary>
    public bool IsPaused => _store.GetSettings().IsPaused;

    /// <summary>From now on it starts runs by itself.</summary>
    /// <param name="start">
    /// Runs the link of the turn and returns when it is done: false when it could not start. The turn is ended for it.
    /// </param>
    public void Start(Func<Turn, Task<bool>> start)
    {
        lock (_lock)
        {
            _start = start;
        }

        Look();
    }

    /// <summary>A run of the link is needed, although nobody asked for it.</summary>
    public void Need(Guid linkId) => Need(linkId, isRetry: false);

    /// <summary>
    /// Files were in use, so the link is run once more (R-CPY-001.C4), also when its task runs only on request: it is the
    /// rest of a run that was asked for. A pause holds it back.
    /// </summary>
    public void TryAgain(Guid linkId) => Need(linkId, isRetry: true);

    /// <summary>
    /// The user asks for a run of these links, one after the other. They come before all that is due by itself, but
    /// interrupt nothing (C5).
    /// </summary>
    public RunRequest Ask(Guid taskId, IEnumerable<Guid> links)
    {
        return Ask([.. links.Select(l => new Asked(taskId, l))]);
    }

    /// <summary>
    /// The user puts files back (R-RST-002). It is no run of a link, but takes its turn like one, so that no run works on
    /// these folders meanwhile.
    /// </summary>
    internal RunRequest Ask(IReadOnlyList<string> read, IReadOnlyList<string> written)
    {
        var use = new LinkUse(Guid.NewGuid(), Guid.NewGuid(), default, SharedBy([.. read, .. written]), read, written);
        return Ask([new Asked(use.Task, use.Link) { Use = use }]);
    }

    /// <summary>Whether a check that has its turn stands in the way of something that waits.</summary>
    internal bool IsAskedToGiveWay
    {
        get
        {
            lock (_lock)
            {
                return _running.Exists(t => t.GiveWay.IsCancellationRequested);
            }
        }
    }

    /// <summary>
    /// A drive or network place is read for a check (R-HLT-003). It keeps its place in the order like all that is asked
    /// for, but its turn is told to give way when something else waits for it.
    /// </summary>
    /// <param name="shared">What it has in common with the runs that it must not go on with.</param>
    internal RunRequest AskToRead(string shared, string folder) =>
        AskToRead(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { shared }, [folder]);

    /// <summary>The same for folders that are looked at before a run (R-RUN-003).</summary>
    internal RunRequest AskToRead(IReadOnlyList<string> folders) => AskToRead(SharedBy(folders), folders);

    private RunRequest AskToRead(HashSet<string> shared, IReadOnlyList<string> folders)
    {
        var use = new LinkUse(Guid.NewGuid(), Guid.NewGuid(), default, shared, folders, []) { GivesWay = true };
        return Ask([new Asked(use.Task, use.Link) { Use = use }]);
    }

    private RunRequest Ask(List<Asked> asked)
    {
        lock (_lock)
        {
            _asked.AddRange(asked);
        }

        Look();
        return new RunRequest(asked, Withdraw);
    }

    /// <summary>
    /// Holds back what is due by itself until it is disposed. For several tasks that the user started together: nothing
    /// is to come between them (C5).
    /// </summary>
    public IDisposable Hold()
    {
        lock (_lock)
        {
            _holds++;
        }

        return new Held(this);
    }

    /// <summary>Holds back every run that nobody asks for, until <see cref="Continue"/>, also over a restart (C6).</summary>
    /// <remarks>A run in progress is finished.</remarks>
    public void Pause()
    {
        var now = _time.GetUtcNow().UtcDateTime;
        _store.ChangeSettings(s => s.IsPaused ? s : s with { PausedSinceUtc = now, IsPauseReminded = false });
        _finder?.Read();
        Look();
    }

    /// <summary>Ends the pause. Everything is scanned then, because nothing was watched meanwhile (R-SCN-002.C11).</summary>
    public void Continue()
    {
        _store.ChangeSettings(s => s with { PausedSinceUtc = null, IsPauseReminded = false });
        _finder?.Read();
        Look();
    }

    /// <summary>What holds for all tasks together.</summary>
    public AppSettings Settings => _store.GetSettings();

    /// <summary>Changes what holds for all tasks together, and returns it. It applies at once.</summary>
    public AppSettings Change(Func<AppSettings, AppSettings> change)
    {
        _store.ChangeSettings(change);
        _finder?.Read(); // other names may be left out now
        OnPowerChanged();
        return _store.GetSettings();
    }

    /// <summary>Looks what can start now. To be called when the computer wakes up: timers stand still meanwhile.</summary>
    public void Look()
    {
        try
        {
            List<Turn> started;
            HashSet<Turn> inTheWay = [];
            Func<Turn, Task<bool>>? start;
            lock (_lock)
            {
                if (_isDisposed)
                {
                    return;
                }

                start = _start;
                started = Pick(inTheWay);
                SetTimer();
                KeepAwake();
            }

            foreach (var turn in inTheWay)
            {
                turn.AskForWay();
            }

            foreach (var turn in started)
            {
                _ = RunAsync(turn, start!);
            }

            Remind();
        }
        catch (Exception e)
        {
            _timer.Change(ToTryAgain, Timeout.InfiniteTimeSpan);
            Failed?.Invoke(e);
        }
    }

    public void Dispose()
    {
        _finder?.Due -= Need;
        _places.Changed -= OnPlaceChanged;
        _power.Changed -= OnPowerChanged;
        lock (_lock)
        {
            _isDisposed = true;
            _asked.ForEach(a => a.Turn.TrySetCanceled());
            if (_isAwake)
            {
                _power.KeepAwake(false);
            }
        }

        _timer.Dispose();
    }

    internal bool PutsOff(Turn turn)
    {
        if (!SavesPower())
        {
            return false;
        }

        lock (_lock)
        {
            _putOff[turn.LinkId] = turn.IsRetry;
        }

        return !HasPowerAgain(turn.LinkId);
    }

    internal void End(Turn turn)
    {
        lock (_lock)
        {
            if (!_running.Remove(turn))
            {
                return;
            }
        }

        Look();
    }

    private DateTimeOffset Now => _time.GetUtcNow();

    private async Task RunAsync(Turn turn, Func<Turn, Task<bool>> start)
    {
        using (turn)
        {
            var hasRun = false;
            try
            {
                hasRun = await start(turn).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                Failed?.Invoke(e);
            }

            if (!hasRun)
            {
                lock (_lock)
                {
                    _due.TryAdd(turn.LinkId, new Due(Now + ToTryAgain, turn.IsRetry) { HasFailed = true });
                }
            }
        }
    }

    private void Need(Guid linkId, bool isRetry)
    {
        lock (_lock)
        {
            if (_due.TryGetValue(linkId, out var due))
            {
                due.IsRetry |= isRetry;
            }
            else
            {
                _due[linkId] = new Due(Now + ToSettle, isRetry);
            }
        }

        Look();
    }

    private void Withdraw(IReadOnlyList<Asked> asked)
    {
        lock (_lock)
        {
            _asked.RemoveAll(asked.Contains);
        }

        // What was given but not taken.
        foreach (var one in asked.Where(a => a.Turn.Task.IsCompletedSuccessfully))
        {
            one.Turn.Task.Result.Dispose();
        }

        Look();
    }

    /// <summary>
    /// Gives leave to all that can run now. What has to wait keeps its place: nothing that would hold it up further
    /// starts before it. To be called with _lock, like all that follows.
    /// </summary>
    /// <param name="inTheWay">Gets the turns that are to give way, because something waits for nothing else.</param>
    /// <returns>The runs to start; those that the user asked for start by themselves.</returns>
    private List<Turn> Pick(HashSet<Turn> inTheWay)
    {
        List<Turn> started = [];
        List<LinkUse> before = [.. _running.Select(t => t.Use)];
        var tasks = _store.GetTasks();
        foreach (var asked in _asked.ToList())
        {
            // A link that is gone needs nothing, and its run finds that out.
            var use = asked.Use ?? UseOf(tasks, asked.Link)
                ?? new LinkUse(asked.Task, asked.Link, default, new HashSet<string>(), [], []);
            if (IsFree(use))
            {
                // It does what was due or put off as well.
                _due.Remove(asked.Link);
                _putOff.Remove(asked.Link);
                _asked.Remove(asked);
                asked.Turn.SetResult(Give(use, isAutomatic: false));
            }
            else
            {
                AskForWay(use);
            }
        }

        if (_start is null || _holds > 0)
        {
            return started;
        }

        var isPaused = IsPaused;
        FindCheckpoints(tasks, isPaused);
        List<(Due Due, LinkUse Use)> waiting = [];
        foreach (var (link, due) in _due.ToList())
        {
            var task = tasks.FirstOrDefault(t => t.Links.Any(l => l.Id == link));
            if (task is not null && due.IsRetry && (isPaused || task.Paused))
            {
                continue; // after the pause
            }

            if (task is null || isPaused || task.Paused || (task.Mode != TaskMode.Automatic && !due.IsRetry) || WaitsForUser(task, link))
            {
                _due.Remove(link);
            }
            else if (!IsReady(task, link) && task.Mode != TaskMode.Automatic)
            {
                // Nobody asks again for this retry, so it is kept. A place that comes back tells; a drive that is to be
                // let go and stays after all does not.
                _due[link] = new Due(IsThere(task, link) ? Now + ToTryAgain : DateTimeOffset.MaxValue, isRetry: true) { IsForPlace = true };
            }
            else if (!IsReady(task, link))
            {
                // The finder asks again once the places are there, and a checkpoint is found again.
                _due.Remove(link);
                _finder?.Ended(link, new RunResult(RunOutcome.NotStarted, 0, 0, []));
            }
            else
            {
                var ready = due.IsForPlace ? _due[link] = new Due(Now + ToSettle, due.IsRetry) : due;
                waiting.Add((ready, UseOf(tasks, link)!));
            }
        }

        foreach (var (due, use) in waiting.OrderBy(w => w.Use.Purpose).ThenBy(w => w.Due.At))
        {
            if (due.HasFailed && due.At > Now)
            {
                continue; // one that cannot start holds up nothing
            }

            // One that settles keeps its place too, or a backup would start before the "same" that belongs before it.
            var isFree = IsFree(use);
            if (!isFree && due.At <= Now)
            {
                AskForWay(use);
            }

            if (isFree && !before.Any(use.Follows) && due.At <= Now)
            {
                _due.Remove(use.Link);
                _putOff.Remove(use.Link);
                if (use.Purpose == TaskPurpose.Checkpoint)
                {
                    _tried[use.Link] = Now;
                }

                started.Add(Give(use, isAutomatic: true, due.IsRetry));
            }
        }

        return started;

        bool IsFree(LinkUse use)
        {
            var isFree = !before.Any(use.Excludes);
            before.Add(use);
            return isFree;
        }

        void AskForWay(LinkUse use)
        {
            var blocking = _running.Where(t => use.Excludes(t.Use)).ToList();
            if (!use.GivesWay && blocking.TrueForAll(t => t.Use.GivesWay))
            {
                inTheWay.UnionWith(blocking);
            }
        }

        Turn Give(LinkUse use, bool isAutomatic, bool isRetry = false)
        {
            var turn = new Turn(this, use, isAutomatic, _arrived.Remove(use.Link), isRetry);
            _running.Add(turn);
            return turn;
        }
    }

    /// <summary>
    /// The first match of a link asks before anything changes. Until the user has answered, another run would only read
    /// everything to ask the same again; the answer starts the run.
    /// </summary>
    private bool WaitsForUser(SyncTask task, Guid link) =>
        !task.Links.First(l => l.Id == link).Matched && _store.GetLastRun(link)?.Outcome == RunOutcome.Held;

    private bool IsReady(SyncTask task, Guid link) => PlacesOf(task, link).All(p => IsThere(p) && !_work.Refuses(p!.Path!));

    private bool IsThere(SyncTask task, Guid link) => PlacesOf(task, link).All(IsThere);

    private static bool IsThere(PlaceFound? place) => place is { State: PlaceState.Present, Path: not null };

    private IEnumerable<PlaceFound?> PlacesOf(SyncTask task, Guid link) =>
        new[] { task.SourceId, task.Links.First(l => l.Id == link).DestinationId }.Select(_places.Last);

    private LinkUse? UseOf(IReadOnlyList<SyncTask> tasks, Guid linkId)
    {
        if (tasks.FirstOrDefault(t => t.Links.Any(l => l.Id == linkId)) is not { } task)
        {
            return null;
        }

        var (source, destination) = (task.SourceId, task.Links.First(l => l.Id == linkId).DestinationId);
        var shared = _store.GetPlaces().Where(p => p.Id == source || p.Id == destination)
            .Select(SharedOf).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<string> first = FolderOf(source), second = FolderOf(destination);
        return task.Purpose == TaskPurpose.Same
            ? new LinkUse(task.Id, linkId, task.Purpose, shared, [], [.. first, .. second])
            : new LinkUse(task.Id, linkId, task.Purpose, shared, first, second);
    }

    private string[] FolderOf(Guid place) => _places.Last(place)?.Path is { } folder ? [folder] : [];

    /// <summary>The drives and network computers on which the folders are.</summary>
    private HashSet<string> SharedBy(IEnumerable<string> folders) =>
        folders.Select(f => _places.Spot(f).Spot).OfType<FolderSpot>()
            .Select(s => s.Kind == PlaceKind.Network ? NetworkPath.HostOf(s.Location) : s.DriveId?.ToString())
            .OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The drive or network computer that a place shares with others; null for the computer's own disks.</summary>
    private static string? SharedOf(Place place) =>
        place.Kind == PlaceKind.Network ? NetworkPath.HostOf(place.Location) : place.DriveId?.ToString();

    private void OnPlaceChanged(Guid place)
    {
        if (_places.Last(place)?.State == PlaceState.Present)
        {
            var links = _store.GetTasks()
                .SelectMany(t => t.Links.Where(l => t.SourceId == place || l.DestinationId == place)).Select(l => l.Id).ToList();
            lock (_lock)
            {
                _arrived.UnionWith(links);
            }

            Look(); // a checkpoint may have waited for it
        }
    }

    private bool SavesPower() =>
        _power.Now is { IsOnMains: false, Percent: < LowBattery } && _store.GetSettings().IsEasyOnBattery;

    // The power can come back between the question and the note.
    private bool HasPowerAgain(Guid link)
    {
        if (SavesPower())
        {
            return false;
        }

        lock (_lock)
        {
            _putOff.Remove(link);
        }

        return true;
    }

    private void OnPowerChanged()
    {
        if (!SavesPower())
        {
            lock (_lock)
            {
                foreach (var (link, isRetry) in _putOff)
                {
                    _due.TryAdd(link, new Due(Now, isRetry));
                }

                _putOff.Clear();
            }
        }

        Look();
    }

    /// <summary>On mains power the computer stays awake while something runs (C8).</summary>
    private void KeepAwake()
    {
        var isNeeded = _running.Count > 0 && _power.Now.IsOnMains;
        if (isNeeded != _isAwake)
        {
            _isAwake = isNeeded;
            _power.KeepAwake(isNeeded);
        }
    }

    private void Remind()
    {
        if (_start is not null && _store.GetSettings() is { IsPauseReminded: false, PausedSinceUtc: { } since }
            && Now.UtcDateTime >= since + LongPause)
        {
            _store.ChangeSettings(s => s with { IsPauseReminded = s.IsPaused });
            PausedLong?.Invoke();
        }
    }

    private void SetTimer()
    {
        var next = _due.Values.Where(d => d.At > Now && d.At < DateTimeOffset.MaxValue).Select(d => d.At).ToList();
        if (_store.GetSettings() is { IsPauseReminded: false, PausedSinceUtc: { } since } && since + LongPause > Now.UtcDateTime)
        {
            next.Add(new DateTimeOffset(since + LongPause, TimeSpan.Zero));
        }

        if (_lookForCheckpoints is { } look && look > Now)
        {
            next.Add(look);
        }

        _timer.Change(next.Count > 0 ? next.Min() - Now : Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    private sealed class Held(Scheduler scheduler) : IDisposable
    {
        private int _isOver;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _isOver, 1) == 0)
            {
                lock (scheduler._lock)
                {
                    scheduler._holds--;
                }

                scheduler.Look();
            }
        }
    }

    private sealed class Due(DateTimeOffset at, bool isRetry)
    {
        /// <summary>When it may start; the last moment there is while only the return of a place can change that.</summary>
        public DateTimeOffset At { get; } = at;

        /// <summary>Whether it is the rest of an earlier run, and so not only for automatic tasks.</summary>
        public bool IsRetry { get; set; } = isRetry;

        /// <summary>Whether it could not be started the last time.</summary>
        public bool HasFailed { get; init; }

        /// <summary>Whether it waits for a place. It settles anew when the place is there.</summary>
        public bool IsForPlace { get; init; }
    }

    internal sealed class Asked(Guid task, Guid link)
    {
        public Guid Task { get; } = task;

        public Guid Link { get; } = link;

        /// <summary>What it touches, when it is no run of a link.</summary>
        public LinkUse? Use { get; init; }

        public TaskCompletionSource<Turn> Turn { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}

/// <summary>Runs that the user asked for and that keep their place in the order until it is disposed.</summary>
public sealed class RunRequest : IDisposable
{
    private readonly IReadOnlyList<Scheduler.Asked> _asked;
    private readonly Action<IReadOnlyList<Scheduler.Asked>> _withdraw;

    internal RunRequest(IReadOnlyList<Scheduler.Asked> asked, Action<IReadOnlyList<Scheduler.Asked>> withdraw) =>
        (_asked, _withdraw) = (asked, withdraw);

    /// <summary>Waits until the link may run. The turn is to be disposed when it has.</summary>
    /// <exception cref="OperationCanceledException">It was cancelled before.</exception>
    public Turn Take(Guid linkId, CancellationToken cancellationToken) =>
        Take(_asked.First(a => a.Link == linkId), cancellationToken);

    /// <summary>The same when only one thing was asked for.</summary>
    internal Turn Take(CancellationToken cancellationToken) => Take(_asked.Single(), cancellationToken);

    private static Turn Take(Scheduler.Asked asked, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var turn = asked.Turn.Task;
        turn.Wait(cancellationToken);
        return turn.Result;
    }

    public void Dispose() => _withdraw(_asked);
}
