namespace BackSync.Core;

/// <summary>
/// What BackSync remembers between runs (A-STORE-1). When a method returns, what it wrote survives a power cut.
/// It may be called from any thread.
/// </summary>
public interface IStore : IDisposable
{
    IReadOnlyList<Place> GetPlaces();

    void SavePlace(Place place);

    IReadOnlyList<Drive> GetDrives();

    void SaveDrive(Drive drive);

    /// <summary>
    /// Puts a new drive in the place of a known one, which is forgotten: all of it, or nothing when it fails. The
    /// links to its places start again without a baseline and history.
    /// </summary>
    void ReplaceDrive(Guid replacedId, Drive drive, DateTime nowUtc);

    /// <summary>The drives of which the user said that they are not the known one.</summary>
    IReadOnlyList<DriveEvidence> GetLeftAlone();

    void LeaveAlone(DriveEvidence evidence);

    IReadOnlyList<SyncTask> GetTasks();

    /// <summary>
    /// Adds the task or changes it. A link that it no longer has is forgotten, with its baseline and runs.
    /// The times of a link that is there already are left as they are.
    /// </summary>
    void SaveTask(SyncTask task);

    IReadOnlyList<BaselineEntry> GetBaseline(Guid linkId);

    /// <summary>Adds or changes entries: all of them, or none when it fails.</summary>
    void SaveBaseline(Guid linkId, IEnumerable<BaselineEntry> entries);

    void RemoveFromBaseline(Guid linkId, IEnumerable<string> paths);

    void StartRun(Guid runId, Guid linkId, DateTime startedUtc);

    /// <summary>Records the result, and the times of the link: the last run, and the last success if it was one.</summary>
    void FinishRun(Guid runId, DateTime endedUtc, RunResult result);

    /// <summary>Remembers that the user was told now that the link is late.</summary>
    void SetReminded(Guid linkId, DateTime remindedUtc);

    /// <summary>The run of the link that started last.</summary>
    StoredRun? GetLastRun(Guid linkId);
}

/// <summary>What was found when the store was opened.</summary>
public enum StoreState
{
    Ready,

    /// <summary>It was damaged. A copy was kept and an empty one started, so every link needs a first match.</summary>
    StartedAgain,

    /// <summary>A newer BackSync wrote it. It was not changed and cannot be used.</summary>
    TooNew,

    /// <summary>It could not be opened, for example because the disk is full. It was not replaced.</summary>
    Unavailable,
}

/// <summary>The result of opening the store. There is a store only when it can be used.</summary>
public sealed record StoreOpening(
    StoreState State, string Path, IStore? Store = null, string? DamagedCopy = null, Exception? Error = null);
