namespace BackSync.Core;

/// <summary>
/// The one backup there is until tasks can be set up, kept in the store like any other task, with its results.
/// </summary>
public sealed class StoredBackup
{
    private const int RemindDays = 30;

    private readonly IStore _store;
    private readonly PlaceRegistry _places;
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
    private volatile IReadOnlyList<string> _away = [];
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
        IStore store, PlaceRegistry places, IFileMover mover, SetAsideStore setAside, SyncEngine engine,
        TimeProvider time, string name, string originalFolder, string backupFolder)
    {
        _store = store;
        _places = places;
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
        _away = SetUp() is { } failed ? [failed] : [];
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
        if (look && _task is { } task)
        {
            _away = FindAway(_places.Resolve(task.SourceId), _places.Resolve(task.Links[0].DestinationId));
        }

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
                Away = _away,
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
    /// places is away no run is started (R-PLC-001.V1).
    /// </summary>
    public RunResult Run(IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        if (_task is null && SetUp() is { } failed)
        {
            return NotStarted([failed]);
        }

        DeleteExpired();
        // Read again, because a drive may have been replaced: its link then starts without history.
        var task = _task = _store.GetTasks()[0];
        var link = task.Links[0];
        var original = _places.Resolve(task.SourceId);
        var backup = _places.Resolve(link.DestinationId);
        if (original is null || backup is null)
        {
            return NotStarted(FindAway(original, backup));
        }

        _away = [];
        var runId = Guid.NewGuid();
        var started = Now;
        lock (_recording)
        {
            _runBefore = _store.GetLastRun(link.Id);
            _store.StartRun(runId, link.Id, started);
            _isRunning = true;
        }

        RunResult result;
        try
        {
            result = _engine.RunBackup(
                original, backup, _store, link.Id, new SetAsideRule(task.Id, task.Name, started, task.KeepDays),
                link.Matched ? null : new FirstMatch(_agreed, Matched), progress, cancellationToken);
            _store.FinishRun(runId, Now, result);
        }
        finally
        {
            lock (_recording)
            {
                _isRunning = false;
            }
        }

        return result.MissingBytes > 0 ? result with { Offer = OldestFor(backup, result.MissingBytes) } : result;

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

            var days = _store.GetTasks().ToDictionary(t => t.Id, t => t.KeepDays);
            try
            {
                _setAside.Expire(backup, now, id => days.TryGetValue(id, out var keep) ? keep : null);
                _lastExpiredUtc = now;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // The drive went away meanwhile; it is tried again with the next call.
            }
        }
    }

    /// <summary>Deletes files set aside before their time, because the user has said so (R-CPY-002.C5).</summary>
    public void MakeRoom(IReadOnlyList<SetAsideFile> files)
    {
        if (_task is { } task && _places.Resolve(task.Links[0].DestinationId) is { } backup)
        {
            _setAside.Delete(backup, files);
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

    private RunResult NotStarted(IReadOnlyList<string> away)
    {
        _away = away;
        return new(RunOutcome.NotStarted, 0, 0, []) { Away = away };
    }

    private string[] FindAway(string? original, string? backup) =>
        [.. original is null ? [OriginalFolder] : (string[])[], .. backup is null ? [BackupFolder] : (string[])[]];

    /// <summary>Makes the two folders places, and the task that uses them. Returns the folder with which that failed.</summary>
    private string? SetUp()
    {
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
