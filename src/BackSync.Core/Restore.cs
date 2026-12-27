namespace BackSync.Core;

/// <summary>A copy that files are put back from: a checkpoint, or a live backup on a drive that this computer does not know (R-RST-002.C5).</summary>
/// <param name="Root">The folder that holds "BackSync Checkpoints", or the live backup itself.</param>
/// <param name="Checkpoint">Null for a live backup, which has no list with fingerprints.</param>
/// <param name="PlaceId">The place, when this computer knows it; then its folder is looked up anew.</param>
/// <param name="MarkerId">What the marker of a live backup says, so that another drive with its letter is not taken for it.</param>
public sealed record RestoreSource(string Root, Checkpoint? Checkpoint, Guid? PlaceId = null, Guid? MarkerId = null);

/// <summary>Where files are put.</summary>
/// <param name="PlaceId">The original when they go back to their old paths; null for a folder in which nothing is replaced (C4).</param>
public sealed record RestoreTarget(string Folder, Guid? PlaceId = null)
{
    /// <summary>For copies that are only looked at and soon deleted. The history does not name them.</summary>
    public bool IsToOpen { get; init; }
}

/// <summary>How putting files back ended.</summary>
public enum RestoreOutcome
{
    /// <summary>Each file is back, or named with the reason why not.</summary>
    Done,
    Stopped,
    SourceAway,
    TargetAway,

    /// <summary>There is not enough room, and nothing was changed.</summary>
    NoRoom,

    /// <summary>The folder belongs to a backup, or to the copy itself, and nothing was changed.</summary>
    TargetRefused,

    /// <summary>One of the drives is being let go, and nothing was changed.</summary>
    DriveLetGo,
}

/// <summary>Why a file was not put back. What was there is still there.</summary>
public enum RestoreReason
{
    /// <summary>Its contents are not those that the checkpoint's list names (C3).</summary>
    Damaged,
    NotInCopy,
    InUse,
    NoRoom,
    TooLarge,
    NameNotAllowed,
    TooLong,

    /// <summary>Another file that was chosen has the same name but for upper and lower case.</summary>
    SameName,

    /// <summary>The path leads out of the folder, through a link, or to BackSync's own files.</summary>
    LeadsElsewhere,

    /// <summary>A folder has the name of the file, or a file that of one of its folders.</summary>
    InTheWay,

    /// <summary>The present file is only online, so it cannot be set aside.</summary>
    OnlineOnly,

    /// <summary>It was changed after it had been put back, so undoing leaves it.</summary>
    ChangedSince,

    /// <summary>It would be in the folder of a backup, whose next run removes it.</summary>
    InBackup,
    Failed,
}

/// <summary>A file that was put back.</summary>
/// <param name="Path">Its path in the copy.</param>
/// <param name="Target">Its path in the folder it was put into.</param>
/// <param name="Hash">Its SHA-256, by which undoing recognises it.</param>
/// <param name="Aside">The run folder that holds the version it replaced; null when there was none.</param>
public sealed record RestoredFile(string Path, string Target, string Hash, string? Aside);

/// <summary>A file that was not put back.</summary>
public sealed record NotRestored(string Path, RestoreReason Reason);

/// <summary>How far it is.</summary>
public sealed record RestoreProgress(int Done, int Count, string Path);

/// <summary>What was done, and what is needed to undo it.</summary>
/// <param name="Folder">Where the files are now.</param>
public sealed record RestoreResult(RestoreOutcome Outcome, RestoreTarget Folder)
{
    public IReadOnlyList<RestoredFile> Restored { get; init; } = [];

    public IReadOnlyList<NotRestored> Left { get; init; } = [];

    /// <summary>The folders that were made, the outermost first.</summary>
    public IReadOnlyList<string> Created { get; init; } = [];

    /// <summary>How many files were there already, with the same contents.</summary>
    public int AlreadyThere { get; init; }

    public long MissingBytes { get; init; }

    /// <summary>Tasks that may ask before they carry these changes on, because so many files were replaced (R-SAF-002).</summary>
    public IReadOnlyList<string> MayAsk { get; init; } = [];
}

/// <summary>A file set aside in one of the present places (C6).</summary>
/// <param name="Place">The name of the place.</param>
/// <param name="DaysLeft">In how many days it is deleted; 0 when that is due.</param>
public sealed record RemovedFile(Guid PlaceId, string Place, string Root, SetAsideFile File, int DaysLeft);

/// <summary>What <see cref="FileRestorer"/> does. None of it is for the thread of the user interface.</summary>
public interface IFileRestorer
{
    /// <inheritdoc cref="FileRestorer.PutBack"/>
    RestoreResult PutBack(
        RestoreSource source, IReadOnlyList<CheckpointFile> files, RestoreTarget target, Action<RestoreProgress>? progress,
        CancellationToken cancellationToken);

    /// <inheritdoc cref="FileRestorer.Undo"/>
    RestoreResult Undo(RestoreResult done, CancellationToken cancellationToken);

    /// <inheritdoc cref="FileRestorer.Removed"/>
    IReadOnlyList<RemovedFile> Removed();

    /// <inheritdoc cref="FileRestorer.BringBack"/>
    RestoreResult BringBack(RemovedFile removed, CancellationToken cancellationToken);

    /// <inheritdoc cref="FileRestorer.LookOn"/>
    IReadOnlyList<RestoreSource> LookOn(string folder, CancellationToken cancellationToken);

    /// <inheritdoc cref="FileRestorer.ContentsOf"/>
    CheckpointContents? ContentsOf(RestoreSource source, CancellationToken cancellationToken);

    /// <inheritdoc cref="FileRestorer.AlsoIn"/>
    IReadOnlyList<string> AlsoIn(RestoreTarget target);
}
