namespace BackSync.Core;

/// <summary>
/// The one backup there is until tasks can be set up, kept in the store like any other task, with its results.
/// </summary>
public sealed class StoredBackup
{
    private const int RemindDays = 30;

    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly IFileMover _mover;
    private readonly SetAsideStore _setAside;
    private readonly Lock _expiring = new();
    private readonly SyncEngine _engine;
    private readonly TimeProvider _time;
    private readonly string _name;
    private readonly DateTime _startedUtc;
    private readonly Lock _recording = new();
    private volatile SyncTask? _task;
    private volatile HeldChanges? _agreed;
    private volatile IReadOnlyList<AwayFolder> _away = []; // only until the task is set up
    private DateTime? _lastExpiredUtc;

    // Guarded by _recording, with what is written about a run.
    private bool _isRunning;
    private StoredRun? _runBefore;
    private DateTime? _remindedUtc;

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
        _work = work;
        _mover = mover;
        _setAside = setAside;
        _engine = engine;
        _time = time;
        _name = name;
        _startedUtc = Now;
        OriginalFolder = originalFolder;
        BackupFolder = backupFolder;

        if (store.GetTasks() is [var known, ..])
        {
            var all = store.GetPlaces().ToDictionary(p => p.Id);
            var destination = all[known.Links[0].DestinationId];
            OriginalFolder = places.Describe(all[known.SourceId]);
            BackupFolder = places.Describe(destination);
            if (destination.HasMarker)
            {
                _task = known;
                return;
            }
        }

        // There is no task yet, or it is from before places were marked: a destination always has a marker since.
        _away = SetUp() is { } failed ? [new(failed)] : [];
    }

    public string OriginalFolder { get; }

    public string BackupFolder { get; }

    /// <summary>
    /// What the status is worked out from (A-HLT-1.K1): what is stored, never what was shown. The run that is going on
    /// is left out, because until its end it is stored as stopped.
    /// </summary>
    /// <param name="look">
    /// Whether to look for the two folders now, which can take long when one is on a network. Otherwise they are
    /// where the last look or run found them.
    /// </param>
    public LinkFacts Facts(bool look)
    {
        var task = _task;
        var away = task is null ? _away
            : look ? LookForAway(task)
            : FindAway(_places.Last(task.SourceId), _places.Last(task.Links[0].DestinationId));

        lock (_recording)
        {
            // Without a link the folders could not be set up yet; the backup is then as old as this start.
            var known = _store.GetTasks() is [var first, ..] ? first : null;
            var link = known?.Links[0];
            return new LinkFacts(link?.CreatedUtc ?? _startedUtc, link?.RemindDays ?? RemindDays)
            {
                LastSuccessUtc = link?.LastSuccessUtc,
                LastRun = _isRunning ? _runBefore : link is null ? null : _store.GetLastRun(link.Id),
                LastRemindedUtc = _remindedUtc ?? link?.LastRemindedUtc,
                IsRunning = _isRunning,
                IsPaused = known?.Paused ?? false,
                Away = away,
            };
        }
    }

    /// <summary>Remembers that the user was told now that the backup is late, also when it cannot be stored.</summary>
    public void Reminded()
    {
        lock (_recording)
        {
            _remindedUtc = Now;
            if (_task is { } task)
            {
                _store.SetReminded(task.Links[0].Id, Now);
            }
        }
    }

    /// <summary>
    /// Runs the backup and records it. If BackSync is cut off, the run is remembered as stopped. While one of the
    /// places is away no run is started (R-PLC-001.V1), nor on a drive that Windows lets go or has let go (R-PLC-004.C5).
    /// </summary>
    public RunResult Run(IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        if (_task is null && SetUp() is { } failed)
        {
            _away = [new(failed)];
            return NotStarted(_away);
        }

        DeleteExpired();
        // Read again, because a drive may have been replaced: its link then starts without history.
        var task = _task = _store.GetTasks()[0];
        var link = task.Links[0];
        var foundOriginal = _places.Look(task.SourceId);
        var foundBackup = _places.Look(link.DestinationId);
        if (foundOriginal.Path is not { } original || foundBackup.Path is not { } backup)
        {
            return NotStarted(FindAway(foundOriginal, foundBackup));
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
            _isRunning = true;
        }

        RunResult result;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
        _places.Changed += StopWhenAway;
        try
        {
            result = _engine.RunBackup(
                original, backup, _store, link.Id, new SetAsideRule(task.Id, task.Name, started, task.KeepDays),
                link.Matched ? null : new FirstMatch(_agreed, Matched), progress, stop.Token, job.NoNewFile);
            _store.FinishRun(runId, Now, result);
        }
        finally
        {
            _places.Changed -= StopWhenAway;
            lock (_recording)
            {
                _isRunning = false;
            }
        }

        if (result.Outcome == RunOutcome.Stopped && !cancellationToken.IsCancellationRequested)
        {
            return result with { Away = job.NoNewFile.IsCancellationRequested ? Refused() : LookForAway(task) };
        }

        return result.MissingBytes > 0 ? result with { Offer = OldestFor(backup, result.MissingBytes) } : result;

        // The drive is still there, but BackSync leaves it alone.
        AwayFolder[] Refused() => FindAway(
            _work.Refuses(original) ? foundOriginal with { State = PlaceState.Away } : foundOriginal,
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

        void Matched()
        {
            var matched = task with { Links = [link with { Matched = true }] };
            _store.SaveTask(matched);
            _task = matched;
            _agreed = null;
        }
    }

    /// <summary>
    /// Remembers that the user agrees to what a held run asked about. It counts for the next runs, until one of them
    /// has matched the folders; after a restart BackSync asks again.
    /// </summary>
    public void Agree(HeldChanges changes) => _agreed = changes;

    /// <summary>
    /// Deletes the files set aside whose days are over (R-CPY-002.C3). It may be called at any time: it does so once
    /// a day, and only while the backup is present.
    /// </summary>
    public void DeleteExpired()
    {
        lock (_expiring)
        {
            var now = Now;
            if (_task is not { } task || now - _lastExpiredUtc < TimeSpan.FromDays(1)
                || _places.Resolve(task.Links[0].DestinationId) is not { } backup)
            {
                return;
            }

            using var job = _work.Begin(backup);
            if (job is null)
            {
                return;
            }

            var days = _store.GetTasks().ToDictionary(t => t.Id, t => t.KeepDays);
            try
            {
                _setAside.Expire(backup, now, id => days.TryGetValue(id, out var keep) ? keep : null, job.NoNewFile);
                _lastExpiredUtc = now;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                // The drive went away or is let go meanwhile; it is tried again with the next call.
            }
        }
    }

    /// <summary>Deletes files set aside before their time, because the user has said so (R-CPY-002.C5).</summary>
    public void MakeRoom(IReadOnlyList<SetAsideFile> files)
    {
        if (_task is not { } task || _places.Resolve(task.Links[0].DestinationId) is not { } backup)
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

    private AwayFolder[] LookForAway(SyncTask task) =>
        FindAway(_places.Look(task.SourceId), _places.Look(task.Links[0].DestinationId));

    /// <summary>A folder that nobody has looked for yet is not counted.</summary>
    private AwayFolder[] FindAway(PlaceFound? original, PlaceFound? backup) =>
        [.. new[] { (OriginalFolder, original), (BackupFolder, backup) }
            .Where(f => f.Item2 is { State: not PlaceState.Present })
            .Select(f => new AwayFolder(f.Item1, f.Item2!.State, f.Item2.LastSeenUtc))];

    /// <summary>Makes the two folders places, and the task that uses them. Returns the folder with which that failed.</summary>
    private string? SetUp()
    {
        using var job = _work.Begin(OriginalFolder, BackupFolder);
        if (job is null)
        {
            return _work.Refuses(OriginalFolder) ? OriginalFolder : BackupFolder;
        }

        if (Prepare(OriginalFolder, PlaceSide.Source) is not { } original)
        {
            return OriginalFolder;
        }

        if (Prepare(BackupFolder, PlaceSide.Destination) is not { } backup)
        {
            return BackupFolder;
        }

        var task = _store.GetTasks() is [var known, ..]
            ? known with { SourceId = original.Id, Links = [known.Links[0] with { DestinationId = backup.Id }] }
            : new SyncTask(
                Guid.NewGuid(), _name, TaskPurpose.Backup, TaskMode.OnRequest, null, 30, [], false,
                original.Id, [new Link(Guid.NewGuid(), backup.Id, RemindDays, Now)]);
        _store.SaveTask(task);
        _away = [];
        _task = task;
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
