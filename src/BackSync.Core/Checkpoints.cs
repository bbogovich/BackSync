namespace BackSync.Core;

/// <summary>A finished checkpoint: a dated copy of a whole folder that nothing changes (M-CHK-1).</summary>
/// <param name="Folder">Its folder in the place that holds it, as a path with slashes.</param>
/// <param name="TotalSize">In bytes.</param>
/// <param name="SkippedCount">How many files it lacks, because they could not be copied.</param>
public sealed record Checkpoint(
    Guid Id, Guid TaskId, string TaskName, DateTime TakenUtc, string Folder, int FileCount, long TotalSize, int SkippedCount);

/// <summary>A file as a checkpoint holds it.</summary>
/// <param name="Hash">Its SHA-256.</param>
public sealed record CheckpointFile(string Path, long Size, DateTime ModifiedUtc, string Hash);

/// <summary>What the list of a checkpoint says.</summary>
public sealed record CheckpointContents(IReadOnlyList<CheckpointFile> Files, IReadOnlyList<SkippedPath> Skipped);

/// <summary>What became of a checkpoint that was to be deleted.</summary>
public enum CheckpointRemoval
{
    Gone,

    /// <summary>Its files are deleted, but its folder holds something that BackSync did not put there, and stays.</summary>
    OthersLeft,

    /// <summary>A part of it could not be deleted. It is no longer shown, and the rest is deleted later.</summary>
    Unfinished,
}

/// <summary>The checkpoints on the drives (A-CHK-1).</summary>
public interface ICheckpoints
{
    /// <summary>The finished checkpoints of the task in the place, the newest first.</summary>
    IReadOnlyList<Checkpoint> List(string root, Guid taskId);

    /// <summary>What the checkpoint holds; null when its list cannot be read.</summary>
    CheckpointContents? Read(string root, Checkpoint checkpoint);

    /// <summary>
    /// The full path of the checkpoint's folder when it holds this file. Null when it does not, and when the path leads
    /// out of the folder: the list is on a drive that others can write to.
    /// </summary>
    string? FolderWith(string root, Checkpoint checkpoint, string path);

    /// <summary>Makes the folder for a new checkpoint, and notes that it is not finished and what it is going to hold.</summary>
    ICheckpointDraft Begin(string root, Guid taskId, string taskName, DateTimeOffset taken, IReadOnlyList<string> files);

    /// <summary>Deletes a checkpoint as a whole. Only for the user, who has agreed to it (R-CHK-001.C8).</summary>
    CheckpointRemoval Delete(string root, Checkpoint checkpoint, CancellationToken cancellationToken = default);

    /// <summary>Whether the place holds something of this task that was never finished, or is being saved now.</summary>
    bool HasUnfinished(string root, Guid taskId);

    /// <summary>Deletes what is left of the checkpoints of this task that never were finished (R-CHK-001.C6).</summary>
    void RemoveUnfinished(string root, Guid taskId, CancellationToken cancellationToken);
}

/// <summary>A checkpoint that is being saved. It counts for nothing until it is finished.</summary>
public interface ICheckpointDraft
{
    /// <summary>The full path of the folder that gets the files.</summary>
    string Root { get; }

    /// <summary>Marks a file that was copied as read-only.</summary>
    void Protect(string path);

    /// <summary>Writes the list and marks the checkpoint as finished; the last step.</summary>
    void Finish(CheckpointContents contents);

    /// <summary>Deletes what was copied so far.</summary>
    void Discard();
}
