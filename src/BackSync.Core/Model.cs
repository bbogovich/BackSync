namespace BackSync.Core;

/// <summary>What a place is on.</summary>
public enum PlaceKind
{
    Computer,
    Network,
    Drive,
}

/// <summary>A folder BackSync works with (M-PLC-1).</summary>
/// <param name="HasMarker">
/// Whether a marker was written into it. Only an original that cannot be written to has none (R-PLC-001.C6).
/// </param>
public sealed record Place(
    Guid Id, string Name, PlaceKind Kind, string Location, DateTime? LastSeenUtc = null, bool HasMarker = true);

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

/// <summary>One destination of a task (M-LNK-1). The two times are written by <see cref="IStore.FinishRun"/> only.</summary>
public sealed record Link(
    Guid Id,
    Guid DestinationId,
    int RemindDays,
    bool Matched = false,
    DateTime? LastRunUtc = null,
    DateTime? LastSuccessUtc = null);

/// <summary>What both sides of a link held when they last agreed on a path (M-FIL-1).</summary>
public sealed record BaselineEntry(
    string Path, bool IsFolder, long SizeA, DateTime TimeAUtc, long SizeB, DateTime TimeBUtc, string? Hash = null);

/// <summary>A run as it is remembered (M-RUN-1). One without an end was cut off and reads as stopped.</summary>
public sealed record StoredRun(
    Guid Id, Guid LinkId, DateTime StartedUtc, DateTime? EndedUtc, RunOutcome Outcome, int Copied, int Replaced);
