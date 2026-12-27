namespace BackSync.Core;

/// <summary>What a place is on.</summary>
public enum PlaceKind
{
    Computer,
    Network,
    Drive,
}

/// <summary>A folder BackSync works with (M-PLC-1).</summary>
/// <param name="Location">On a drive it is the path below the root of the drive, without a letter.</param>
/// <param name="DriveId">The drive it is on; only when the kind is <see cref="PlaceKind.Drive"/>.</param>
/// <param name="HasMarker">
/// Whether a marker was written into it. Only an original that cannot be written to has none (R-PLC-001.C6).
/// </param>
public sealed record Place(
    Guid Id, string Name, PlaceKind Kind, string Location, DateTime? LastSeenUtc = null, bool HasMarker = true,
    Guid? DriveId = null);

/// <summary>What a task is for.</summary>
public enum TaskPurpose
{
    Same,
    Backup,
    Checkpoint,
}

/// <summary>When a task runs.</summary>
public enum TaskMode
{
    Automatic,
    OnRequest,
}

/// <summary>How often a checkpoint is saved.</summary>
public enum RepeatEvery
{
    Week,
    Month,
    Quarter,
}

/// <summary>One arrangement between a source and one or more destinations (M-TSK-1).</summary>
public sealed record SyncTask(
    Guid Id,
    string Name,
    TaskPurpose Purpose,
    TaskMode Mode,
    RepeatEvery? Repeat,
    int KeepDays,
    IReadOnlyList<string> Exclude,
    bool Paused,
    Guid SourceId,
    IReadOnlyList<Link> Links);

/// <summary>
/// One destination of a task (M-LNK-1). The times of the last run and success are written by
/// <see cref="IStore.FinishRun"/> only, that of the last reminder by <see cref="IStore.SetReminded"/>.
/// </summary>
/// <param name="CreatedUtc">When it was made. It counts for the reminder while there is no success.</param>
/// <param name="LastRemindedUtc">When the user was last told that it is late.</param>
public sealed record Link(
    Guid Id,
    Guid DestinationId,
    int RemindDays,
    DateTime CreatedUtc,
    bool Matched = false,
    DateTime? LastRunUtc = null,
    DateTime? LastSuccessUtc = null,
    DateTime? LastRemindedUtc = null);

/// <summary>What both sides of a link held when they last agreed on a path (M-FIL-1).</summary>
public sealed record BaselineEntry(
    string Path, bool IsFolder, long SizeA, DateTime TimeAUtc, long SizeB, DateTime TimeBUtc, string? Hash = null)
{
    /// <summary>No file has this size: a side with it counts as changed, though its size and time tell nothing.</summary>
    internal const long Changed = -1;

    /// <summary>
    /// The side to which the user has brought the path back since then (R-RST-002.C7). While the other side lacks it, it
    /// is new there, and not deleted.
    /// </summary>
    public Side? BroughtBack { get; init; }
}

/// <summary>A run as it is remembered (M-RUN-1). One without an end was cut off and reads as stopped.</summary>
/// <param name="Skipped">How many files were left as they are; null for a run from before this was counted.</param>
public sealed record StoredRun(
    Guid Id, Guid LinkId, DateTime StartedUtc, DateTime? EndedUtc, RunOutcome Outcome, int Copied, int Replaced,
    int? Skipped = null);
