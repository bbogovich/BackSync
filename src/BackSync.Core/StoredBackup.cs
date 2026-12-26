namespace BackSync.Core;

/// <summary>
/// The one backup there is until tasks can be set up, kept in the store like any other task, with its results.
/// </summary>
public sealed class StoredBackup
{
    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly IFileMover _mover;
    private readonly SyncEngine _engine;
    private readonly TimeProvider _time;
    private readonly string _name;
    private SyncTask? _task;

    /// <summary>
    /// Takes the first task of the store, or adds one for the two folders, which are BackSync's own: they are made
    /// and marked now. When that fails it is tried again with each run.
    /// </summary>
    public StoredBackup(
        IStore store, PlaceRegistry places, IFileMover mover, SyncEngine engine, TimeProvider time,
        string name, string originalFolder, string backupFolder)
    {
        _store = store;
        _places = places;
        _mover = mover;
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

        var link = _task!.Links[0];
        var original = _places.Resolve(_task.SourceId);
        var backup = _places.Resolve(link.DestinationId);
        if (original is null || backup is null)
        {
            return NotStarted([.. original is null ? [OriginalFolder] : (string[])[], .. backup is null ? [BackupFolder] : (string[])[]]);
        }

        var runId = Guid.NewGuid();
        _store.StartRun(runId, link.Id, Now);
        var result = _engine.RunBackup(original, backup, progress, cancellationToken);
        _store.FinishRun(runId, Now, result);
        return result;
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
