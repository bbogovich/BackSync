using System.Collections.Concurrent;

namespace BackSync.Core;

/// <summary>What came of the run to one destination: a result, or the error that ended it.</summary>
/// <param name="LinkId">Empty while the folders could not be set up.</param>
/// <param name="Folder">What to call the destination, as <see cref="PlaceRegistry.Describe"/> does.</param>
public sealed record DestinationRun(Guid LinkId, string Folder, RunResult? Result, Exception? Error = null);

/// <summary>What the status of one destination is worked out from.</summary>
/// <param name="LinkId">Empty while the folders could not be set up.</param>
/// <param name="Folder">What to call the destination, as <see cref="PlaceRegistry.Describe"/> does.</param>
public sealed record DestinationFacts(Guid LinkId, string Folder, LinkFacts Facts)
{
    /// <summary>Whether the last run is held for a large change, rather than because it is the first (R-SAF-002).</summary>
    public bool IsLargeHeld { get; init; }

    /// <summary>What is held; null after a restart, until BackSync has looked again.</summary>
    public LargeChange? Large { get; init; }
}

/// <summary>
/// The one backup there is until tasks can be set up, kept in the store like any other task, with its results. It can
/// have several destinations, each with its own link (R-BAK-002).
/// </summary>
public sealed class StoredBackup
{
    private const int RemindDays = 7;
    private const int RemindDaysOffSite = 45; // such a drive is seldom at hand

    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly FolderPairs _pairs;
    private readonly DriveWork _work;
    private readonly IFileMover _mover;
    private readonly SetAsideStore _setAside;
    private readonly Lock _expiring = new();
    private readonly SyncEngine _engine;
    private readonly TimeProvider _time;
    private readonly string _name;
    private readonly DateTime _startedUtc;
    private readonly Lock _recording = new();
    private readonly string _backupFolder;
    private volatile bool _isSetUp;
    private volatile IReadOnlyList<AwayFolder> _away = []; // only until the task is set up

    // Held while the task is read and saved again, so that no link is lost.
    private readonly Lock _changing = new();

    // By link, and only until a restart.
    private readonly ConcurrentDictionary<Guid, HeldChanges> _agreed = [];
    private readonly ConcurrentDictionary<Guid, LargeChange> _agreedLarge = [];
    private readonly ConcurrentDictionary<Guid, LargeChange> _large = []; // what is held, for the user to see
    private readonly Dictionary<Guid, DateTime> _lastExpiredUtc = []; // by place, guarded by _expiring

    // Guarded by _recording, with what is written about a run.
    private readonly Dictionary<Guid, DateTime> _remindedUtc = [];
    private Guid? _runningLink;
    private StoredRun? _runBefore;

    /// <summary>
    /// Takes the first task of the store, or adds one for the two folders, which are BackSync's own: they are made
    /// and marked now. When that fails it is tried again with each run.
    /// </summary>
    public StoredBackup(
        IStore store, PlaceRegistry places, DriveWork work, IFileMover mover, SetAsideStore setAside,
        SyncEngine engine, TimeProvider time, string name, string originalFolder, string backupFolder)
    {
        _store = store;
        _places = places;
        _pairs = new FolderPairs(store, places);
        _work = work;
        _mover = mover;
        _setAside = setAside;
        _engine = engine;
        _time = time;
        _name = name;
        _startedUtc = Now;
        OriginalFolder = originalFolder;
        _backupFolder = backupFolder;

        if (store.GetTasks() is [var known, ..])
        {
            var all = store.GetPlaces().ToDictionary(p => p.Id);
            var destination = all[known.Links[0].DestinationId];
            OriginalFolder = places.Describe(all[known.SourceId]);
            _backupFolder = places.Describe(destination);
            if (destination.HasMarker)
            {
                _isSetUp = true;
                return;
            }
        }

        // There is no task yet, or it is from before places were marked: a destination always has a marker since.
        _away = SetUp() is { } failed ? [new(failed)] : [];
    }

    public string OriginalFolder { get; }

    /// <summary>
    /// What the status of each destination is worked out from (A-HLT-1.K1): what is stored, never what was shown. The
    /// run that is going on is left out, because until its end it is stored as stopped.
    /// </summary>
    /// <param name="look">
    /// Whether to look for the folders now, which can take long when one is on a network. Otherwise they are
    /// where the last look or run found them.
    /// </param>
    public IReadOnlyList<DestinationFacts> Facts(bool look)
    {
        if (!_isSetUp)
        {
            lock (_recording)
            {
                // Without a link the backup is as old as this start.
                var known = _store.GetTasks() is [var first, ..] ? first : null;
                return [FactsOf(known, known?.Links[0], _backupFolder, _away)];
            }
        }

        var task = _store.GetTasks()[0];
        var original = Find(task.SourceId);
        var found = task.Links.ToDictionary(l => l.Id, l => Find(l.DestinationId));
        if (look)
        {
            foreach (var link in task.Links)
            {
                LookAtLarge(link, original?.Path, found[link.Id]?.Path);
            }
        }

        lock (_recording)
        {
            task = _store.GetTasks()[0]; // a run may have ended during the look
            return
            [
                .. task.Links.Select(link =>
                {
                    var folder = NameOf(link);
                    return FactsOf(task, link, folder, FindAway(original, folder, found.GetValueOrDefault(link.Id)));
                }),
            ];
        }

        PlaceFound? Find(Guid place) => look ? _places.Look(place) : _places.Last(place);
    }

    /// <summary>Remembers that the user was told now that this backup is late, also when it cannot be stored.</summary>
    public void Reminded(Guid linkId)
    {
        lock (_recording)
        {
            _remindedUtc[linkId] = Now;
            _store.SetReminded(linkId, Now);
        }
    }

    /// <summary>
    /// The largest file of the original when the drive of the folder cannot hold it, for the setup to name it; null when
    /// everything fits (R-CPY-003.C2, C3). While the original is away nothing is known of its files.
    /// </summary>
    public FileEntry? TooLargeFor(string folder, CancellationToken cancellationToken = default) =>
        _isSetUp && _places.Look(_store.GetTasks()[0].SourceId).Path is { } original
            ? _engine.TooLargeFor(original, folder, cancellationToken)
            : null;

    /// <summary>
    /// Adds a destination, which gets everything with its first run. The others stay as they are (R-BAK-002.C4).
    /// Returns why the folder cannot be one, or null.
    /// </summary>
    public FolderRefusal? AddDestination(string folder)
    {
        using var job = _work.Begin(folder);
        if (job is null || (!_isSetUp && SetUp() is not null))
        {
            return new FolderRefusal(PlaceRefusal.CannotOpen);
        }

        // Before the folder gets its marker: nothing is written to a drive that is not taken.
        if (_pairs.Check(_store.GetTasks()[0], folder) is { } refusal)
        {
            return refusal;
        }

        if (TooLargeFor(folder) is not null)
        {
            return new FolderRefusal(PlaceRefusal.FileTooLarge);
        }

        var choice = _places.Choose(folder, TaskPurpose.Backup, PlaceSide.Destination);
        if (choice.Place is not { } place)
        {
            return choice.Refusal is { } reason ? new FolderRefusal(reason) : null;
        }

        lock (_changing)
        {
            var task = _store.GetTasks()[0];
            if (task.SourceId == place.Id || task.Links.Any(l => l.DestinationId == place.Id))
            {
                return new FolderRefusal(PlaceRefusal.AlreadyUsed);
            }

            _store.SaveTask(task with { Links = [.. task.Links, NewLink(place)] });
            return null;
        }
    }

    /// <summary>
    /// Runs the backup to one destination after the other, and records each run for itself: one that is away or fails
    /// does not hold up the others (R-BAK-002.C2). Only what the user stops is not started for the rest.
    /// </summary>
    /// <param name="ended">Told of each destination when it is done.</param>
    public IReadOnlyList<DestinationRun> Run(
        IProgress<RunProgress>? progress, CancellationToken cancellationToken, Action<DestinationRun>? ended = null)
    {
        var runs = new List<DestinationRun>();
        if (!_isSetUp && SetUp() is { } failed)
        {
            _away = [new(failed)];
            var known = _store.GetTasks() is [{ Links: [var first, ..] }, ..] ? first.Id : Guid.Empty;
            End(new DestinationRun(known, _backupFolder, NotStarted(_away)));
            return runs;
        }

        PlaceFound? original = null;
        foreach (var id in _store.GetTasks()[0].Links.Select(l => l.Id))
        {
            // Read again, because a drive may have been replaced: its link then starts without history.
            var task = _store.GetTasks()[0];
            if (task.Links.FirstOrDefault(l => l.Id == id) is not { } link)
            {
                continue;
            }

            var folder = NameOf(link);
            DestinationRun run;
            try
            {
                DeleteExpired(link.DestinationId);

                // It can go away between two runs. One that is away is not looked for again, which can take long.
                original = original is { Path: null } ? original : _places.Look(task.SourceId);
                run = new DestinationRun(id, folder, RunTo(task, link, folder, original, progress, cancellationToken));
            }
            catch (Exception e)
            {
                run = new DestinationRun(id, folder, null, e);
            }

            End(run);
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        return runs;

        void End(DestinationRun run)
        {
            runs.Add(run);
            ended?.Invoke(run);
        }
    }

    /// <summary>
    /// If BackSync is cut off, the run is remembered as stopped. While one of the places is away no run is started
    /// (R-PLC-001.V1), nor on a drive that Windows lets go or has let go (R-PLC-004.C5).
    /// </summary>
    private RunResult RunTo(
        SyncTask task, Link link, string folder, PlaceFound foundOriginal, IProgress<RunProgress>? progress,
        CancellationToken cancellationToken)
    {
        var foundBackup = _places.Look(link.DestinationId);
        if (foundOriginal.Path is not { } original || foundBackup.Path is not { } backup)
        {
            return NotStarted(FindAway(foundOriginal, folder, foundBackup));
        }

        using var job = _work.Begin(original, backup);
        if (job is null)
        {
            return NotStarted(Refused());
        }

        var runId = Guid.NewGuid();
        var started = Now;
        lock (_recording)
        {
            _runBefore = _store.GetLastRun(link.Id);
            _store.StartRun(runId, link.Id, started);
            _runningLink = link.Id;
        }

        RunResult result;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
        _places.Changed += StopWhenAway;
        try
        {
            result = _engine.RunBackup(
                original, backup, _store, link.Id, new SetAsideRule(task.Id, task.Name, started, task.KeepDays),
                link.Matched ? null : new FirstMatch(_agreed.GetValueOrDefault(link.Id), Matched),
                _agreedLarge.TryGetValue(link.Id, out var large) ? [large] : null, progress, stop.Token,
                job.NoNewFile);
            Remember(link.Id, result);
            _store.FinishRun(runId, Now, result);
        }
        finally
        {
            _places.Changed -= StopWhenAway;
            lock (_recording)
            {
                _runningLink = null;
            }
        }

        if (result.Outcome == RunOutcome.Stopped && !cancellationToken.IsCancellationRequested)
        {
            return result with
            {
                Away = job.NoNewFile.IsCancellationRequested ? Refused()
                    : FindAway(_places.Look(task.SourceId), folder, _places.Look(link.DestinationId)),
            };
        }

        return result.MissingBytes > 0 ? result with { Offer = OldestFor(backup, result.MissingBytes) } : result;

        // The drive is still there, but BackSync leaves it alone.
        AwayFolder[] Refused() => FindAway(
            _work.Refuses(original) ? foundOriginal with { State = PlaceState.Away } : foundOriginal,
            folder,
            _work.Refuses(backup) ? foundBackup with { State = PlaceState.Away } : foundBackup);

        // The run would find out by itself, but on a network only after a long time (R-PLC-003.C8).
        void StopWhenAway(Guid place)
        {
            if ((place == task.SourceId || place == link.DestinationId) && _places.Last(place)?.State != PlaceState.Present)
            {
                try
                {
                    stop.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // The run has just ended.
                }
            }
        }

        // The other links are saved as they are now: one may have been added since the run started.
        void Matched()
        {
            lock (_changing)
            {
                var now = _store.GetTasks()[0];
                _store.SaveTask(now with { Links = [.. now.Links.Select(l => l.Id == link.Id ? l with { Matched = true } : l)] });
            }

            _agreed.TryRemove(link.Id, out _);
        }
    }

    /// <summary>
    /// Remembers that the user agrees to what a held run of this destination asked about. It counts for its next runs,
    /// until one of them has matched the folders; after a restart BackSync asks again.
    /// </summary>
    public void Agree(Guid linkId, HeldChanges changes) => _agreed[linkId] = changes;

    /// <summary>
    /// The same for a large change (R-SAF-002.C6). It counts for this destination alone, until a run has reached its end
    /// or asks again.
    /// </summary>
    public void Agree(Guid linkId, LargeChange change) => _agreedLarge[linkId] = change;

    /// <summary>Copies the files of a large change from this destination back to the original (R-SAF-002.C7).</summary>
    /// <remarks>What could not be put back goes on waiting: the next run is held for it.</remarks>
    public RunResult PutBack(Guid linkId, LargeChange change, CancellationToken cancellationToken)
    {
        _agreedLarge.TryRemove(linkId, out _);
        var task = _store.GetTasks()[0];
        if (task.Links.FirstOrDefault(l => l.Id == linkId) is not { } link)
        {
            return NotStarted([]);
        }

        var (foundOriginal, foundBackup) = (_places.Look(task.SourceId), _places.Look(link.DestinationId));
        if (foundOriginal.Path is not { } original || foundBackup.Path is not { } backup)
        {
            return NotStarted(FindAway(foundOriginal, NameOf(link), foundBackup));
        }

        using var job = _work.Begin(original, backup);
        if (job is null)
        {
            return NotStarted([]);
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
        return _engine.PutBack(
            original, backup, _store, linkId, new SetAsideRule(task.Id, task.Name, Now, task.KeepDays), change, stop.Token,
            job.NoNewFile);
    }

    /// <summary>What a run found out about large changes: the question that waits now, and whether the answer has been used.</summary>
    private void Remember(Guid linkId, RunResult result)
    {
        if (result.Outcome is RunOutcome.Complete or RunOutcome.CompleteWithSkips or RunOutcome.Held)
        {
            _agreedLarge.TryRemove(linkId, out _);
            Show(linkId, result.Large);
        }
    }

    // A backup has one side on which a change can arise.
    private void Show(Guid linkId, IReadOnlyList<LargeChange> large)
    {
        if (large is [var change, ..])
        {
            _large[linkId] = change;
        }
        else
        {
            _large.TryRemove(linkId, out _);
        }
    }

    /// <summary>
    /// Looks whether the large change for which the last run is held is still there, and withdraws the question when it is
    /// not (R-SAF-002.C8). What cannot be read now changes nothing.
    /// </summary>
    private void LookAtLarge(Link link, string? original, string? backup)
    {
        StoredRun? held;
        lock (_recording)
        {
            held = _store.GetLastRun(link.Id);
            if (!link.Matched || held?.Outcome != RunOutcome.Held || _runningLink is not null || original is null || backup is null)
            {
                return;
            }
        }

        using var job = _work.Begin(original, backup);
        if (job is null)
        {
            return;
        }

        LargeChangeLook? seen;
        try
        {
            seen = _engine.LookAtBackup(original, backup, _store, link.Id, job.NoNewFile);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return;
        }

        lock (_recording)
        {
            // A run that has started meanwhile knows better.
            if (seen is not null && _store.GetLastRun(link.Id)?.Id == held.Id)
            {
                _store.SetWaiting(link.Id, seen.Waiting);
                Show(link.Id, seen.Large);
            }
        }
    }

    /// <summary>
    /// Deletes the files set aside whose days are over (R-CPY-002.C3). It may be called at any time: it does so once
    /// a day for each folder, and only while that is present. In the original there are some after "Put them back".
    /// </summary>
    public void DeleteExpired()
    {
        if (_isSetUp)
        {
            var task = _store.GetTasks()[0];
            foreach (var place in task.Links.Select(l => l.DestinationId).Prepend(task.SourceId))
            {
                DeleteExpired(place);
            }
        }
    }

    private void DeleteExpired(Guid place)
    {
        lock (_expiring)
        {
            var now = Now;
            if ((_lastExpiredUtc.TryGetValue(place, out var last) && now - last < TimeSpan.FromDays(1))
                || _places.Resolve(place) is not { } folder)
            {
                return;
            }

            using var job = _work.Begin(folder);
            if (job is null)
            {
                return;
            }

            var days = _store.GetTasks().ToDictionary(t => t.Id, t => t.KeepDays);
            try
            {
                _setAside.Expire(folder, now, id => days.TryGetValue(id, out var keep) ? keep : null, job.NoNewFile);
                _lastExpiredUtc[place] = now;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                // The drive went away or is let go meanwhile; it is tried again with the next call.
            }
        }
    }

    /// <summary>Deletes files set aside on this destination before their time, because the user has said so (R-CPY-002.C5).</summary>
    public void MakeRoom(Guid linkId, IReadOnlyList<SetAsideFile> files)
    {
        if (!_isSetUp || _store.GetTasks()[0].Links.FirstOrDefault(l => l.Id == linkId) is not { } link
            || _places.Resolve(link.DestinationId) is not { } backup)
        {
            return;
        }

        using var job = _work.Begin(backup);
        if (job is null)
        {
            return;
        }

        try
        {
            _setAside.Delete(backup, files, job.NoNewFile);
        }
        catch (OperationCanceledException)
        {
            // The drive is let go; what was not deleted is offered again when there is still too little room.
        }
    }

    /// <summary>The oldest files set aside that make up the missing room, or none when all of them do not.</summary>
    private List<SetAsideFile> OldestFor(string backup, long missing)
    {
        var offer = new List<SetAsideFile>();
        try
        {
            foreach (var file in _setAside.List(backup))
            {
                offer.Add(file);
                missing -= file.Size;
                if (missing <= 0)
                {
                    return offer;
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nothing is offered that cannot be listed.
        }

        return [];
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private static RunResult NotStarted(IReadOnlyList<AwayFolder> away) => new(RunOutcome.NotStarted, 0, 0, []) { Away = away };

    private string NameOf(Link link) =>
        _store.GetPlaces().FirstOrDefault(p => p.Id == link.DestinationId) is { } place ? _places.Describe(place) : _backupFolder;

    /// <summary>To be called with _recording. Without a link the folders could not be set up yet.</summary>
    private DestinationFacts FactsOf(SyncTask? task, Link? link, string folder, IReadOnlyList<AwayFolder> away)
    {
        var id = link?.Id ?? Guid.Empty;
        var isRunning = _runningLink == id;
        var last = isRunning ? _runBefore : link is null ? null : _store.GetLastRun(id);
        var isLarge = link is { Matched: true } && last?.Outcome == RunOutcome.Held;
        if (isLarge && _store.GetWaiting(id).Count == 0)
        {
            (isLarge, last) = (false, null); // the question was withdrawn; how it stands is up to the last success
        }

        return new(id, folder, new LinkFacts(link?.CreatedUtc ?? _startedUtc, link?.RemindDays ?? RemindDays)
        {
            LastSuccessUtc = link?.LastSuccessUtc,
            LastRun = last,
            LastRemindedUtc = _remindedUtc.TryGetValue(id, out var reminded) ? reminded : link?.LastRemindedUtc,
            IsRunning = isRunning,
            IsPaused = task?.Paused ?? false,
            Away = away,
        })
        {
            IsLargeHeld = isLarge,
            Large = isLarge ? _large.GetValueOrDefault(id) : null,
        };
    }

    /// <summary>A folder that nobody has looked for yet is not counted.</summary>
    private AwayFolder[] FindAway(PlaceFound? original, string folder, PlaceFound? backup) =>
        [.. new[] { (OriginalFolder, original), (folder, backup) }
            .Where(f => f.Item2 is { State: not PlaceState.Present })
            .Select(f => new AwayFolder(f.Item1, f.Item2!.State, f.Item2.LastSeenUtc))];

    /// <summary>R-BAK-002.C5.</summary>
    private Link NewLink(Place destination) => new(
        Guid.NewGuid(), destination.Id,
        _store.GetDrives().Any(d => d.Id == destination.DriveId && d.OffSite) ? RemindDaysOffSite : RemindDays, Now);

    /// <summary>Makes the two folders places, and the task that uses them. Returns the folder with which that failed.</summary>
    private string? SetUp()
    {
        using var job = _work.Begin(OriginalFolder, _backupFolder);
        if (job is null)
        {
            return _work.Refuses(OriginalFolder) ? OriginalFolder : _backupFolder;
        }

        if (Prepare(OriginalFolder, PlaceSide.Source) is not { } original)
        {
            return OriginalFolder;
        }

        if (Prepare(_backupFolder, PlaceSide.Destination) is not { } backup)
        {
            return _backupFolder;
        }

        lock (_changing)
        {
            _store.SaveTask(_store.GetTasks() is [var known, ..]
                ? known with
                {
                    SourceId = original.Id,
                    Links = [known.Links[0] with { DestinationId = backup.Id }, .. known.Links.Skip(1)],
                }
                : new SyncTask(
                    Guid.NewGuid(), _name, TaskPurpose.Backup, TaskMode.OnRequest, null, 30, [], false,
                    original.Id, [NewLink(backup)]));
        }

        _away = [];
        _isSetUp = true;
        return null;
    }

    private Place? Prepare(string folder, PlaceSide side)
    {
        try
        {
            _mover.CreateFolder(folder, "");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        return _places.Choose(folder, TaskPurpose.Backup, side).Place;
    }
}
