namespace BackSync.Core;

/// <summary>
/// The one backup there is until tasks can be set up, kept in the store like any other task, with its results.
/// </summary>
public sealed class StoredBackup
{
    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly IFileMover _mover;
    private readonly SetAsideStore _setAside;
    private readonly Lock _expiring = new();
    private readonly SyncEngine _engine;
    private readonly TimeProvider _time;
    private readonly string _name;
    private volatile SyncTask? _task;
    private volatile HeldChanges? _agreed;
    private DateTime? _lastExpiredUtc;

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
        OriginalFolder = originalFolder;
        BackupFolder = backupFolder;

        if (store.GetTasks() is [var known, ..])
        {
            var all = store.GetPlaces().ToDictionary(p => p.Id);
            var destination = all[known.Links[0].DestinationId];
            OriginalFolder = all[known.SourceId].Location;
            BackupFolder = destination.Location;
            LastSuccessUtc = known.Links[0].LastSuccessUtc;
            if (destination.HasMarker)
            {
                _task = known;
                return;
            }
        }

        // There is no task yet, or it is from before places were marked: a destination always has a marker since.
        _ = SetUp();
    }

    public string OriginalFolder { get; }

    public string BackupFolder { get; }

    /// <summary>The end of the last complete run before BackSync was started.</summary>
    public DateTime? LastSuccessUtc { get; }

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
        var task = _task!;
        var link = task.Links[0];
        var original = _places.Resolve(task.SourceId);
        var backup = _places.Resolve(link.DestinationId);
        if (original is null || backup is null)
        {
            return NotStarted([.. original is null ? [OriginalFolder] : (string[])[], .. backup is null ? [BackupFolder] : (string[])[]]);
        }

        var runId = Guid.NewGuid();
        var started = Now;
        _store.StartRun(runId, link.Id, started);
        var result = _engine.RunBackup(
            original, backup, _store, link.Id, new SetAsideRule(task.Id, task.Name, started, task.KeepDays),
            link.Matched ? null : new FirstMatch(_agreed, Matched), progress, cancellationToken);
        _store.FinishRun(runId, Now, result);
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

    private static RunResult NotStarted(IReadOnlyList<string> away) =>
        new(RunOutcome.NotStarted, 0, 0, []) { Away = away };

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
                original.Id, [new Link(Guid.NewGuid(), backup.Id, 30)]);
        _store.SaveTask(task);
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
