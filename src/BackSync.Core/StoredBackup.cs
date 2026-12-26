namespace BackSync.Core;

/// <summary>
/// The one backup there is until tasks can be set up, kept in the store like any other task, with its results.
/// </summary>
public sealed class StoredBackup
{
    private readonly IStore _store;
    private readonly SyncEngine _engine;
    private readonly TimeProvider _time;
    private readonly Guid _linkId;

    /// <summary>Takes the first task of the store, or adds one for the two folders.</summary>
    public StoredBackup(
        IStore store, SyncEngine engine, TimeProvider time, string name, string originalFolder, string backupFolder)
    {
        _store = store;
        _engine = engine;
        _time = time;

        var task = store.GetTasks() is [var known, ..] ? known : Add(store, name, originalFolder, backupFolder);
        var places = store.GetPlaces().ToDictionary(p => p.Id);
        _linkId = task.Links[0].Id;
        OriginalFolder = places[task.SourceId].Location;
        BackupFolder = places[task.Links[0].DestinationId].Location;
        LastSuccessUtc = task.Links[0].LastSuccessUtc;
    }

    public string OriginalFolder { get; }

    public string BackupFolder { get; }

    /// <summary>The end of the last complete run before BackSync was started.</summary>
    public DateTime? LastSuccessUtc { get; }

    /// <summary>Runs the backup and records it. If BackSync is cut off, the run is remembered as stopped.</summary>
    public RunResult Run(IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        var runId = Guid.NewGuid();
        _store.StartRun(runId, _linkId, Now);
        var result = _engine.RunBackup(OriginalFolder, BackupFolder, progress, cancellationToken);
        _store.FinishRun(runId, Now, result);
        return result;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private static SyncTask Add(IStore store, string name, string originalFolder, string backupFolder)
    {
        var original = new Place(Guid.NewGuid(), Path.GetFileName(originalFolder), PlaceKind.Computer, originalFolder);
        var backup = new Place(Guid.NewGuid(), Path.GetFileName(backupFolder), PlaceKind.Computer, backupFolder);
        var task = new SyncTask(
            Guid.NewGuid(), name, TaskPurpose.Backup, TaskMode.OnRequest, null, 30, [], false,
            original.Id, [new Link(Guid.NewGuid(), backup.Id, 30)]);
        store.SavePlace(original);
        store.SavePlace(backup);
        store.SaveTask(task);
        return task;
    }
}
