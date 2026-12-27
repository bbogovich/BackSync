namespace BackSync.Core;

/// <summary>What became of a file since a checkpoint was saved (R-RST-001).</summary>
public enum FileChange
{
    /// <summary>Its contents are those of the checkpoint, whatever its time says (V1).</summary>
    Same,

    /// <summary>Nothing is at its path, or a folder is. A file that could not be looked for is never called deleted (C3).</summary>
    Deleted,

    Changed,

    /// <summary>It has the size of then and another time. Its contents are still to be read.</summary>
    ToBeRead,

    /// <summary>Not known, because the folder or the file could not be looked at.</summary>
    Unknown,
}

/// <summary>A file of a checkpoint, and what is at its path in the original now.</summary>
/// <param name="Then">The file as the checkpoint holds it. Its path is where it belongs in the original.</param>
/// <param name="Now">The file as it is now; null when it is deleted or not known.</param>
/// <param name="Reason">Why it is <see cref="FileChange.Unknown"/>; null when all of the original could not be looked at.</param>
public sealed record FileSinceCheckpoint(CheckpointFile Then, FileChange Change, FileEntry? Now = null, SkipReason? Reason = null);

/// <summary>How far a comparison came.</summary>
public enum ComparisonState
{
    /// <summary>Every file was looked at. Single ones can still be <see cref="FileChange.Unknown"/>.</summary>
    Complete,

    /// <summary>It was cancelled, or a drive is to be unplugged. What was not compared by then is unknown.</summary>
    Stopped,

    /// <summary>The original could not be reached, or went away meanwhile. What was not compared by then is unknown.</summary>
    OriginalAway,

    /// <summary>The drive with the checkpoint is away or let go; nothing is known.</summary>
    CheckpointAway,

    /// <summary>The list of the checkpoint is gone or damaged; nothing is known.</summary>
    ListUnreadable,
}

/// <summary>A checkpoint beside the original as it is now.</summary>
/// <param name="Files">Every file of the checkpoint, in the order of its list. Files that are new since are not in it.</param>
/// <param name="Missing">What could not be copied when the checkpoint was saved, so that it says nothing about it.</param>
public sealed record CheckpointComparison(
    TaskCheckpoint Checkpoint, ComparisonState State, IReadOnlyList<FileSinceCheckpoint> Files, IReadOnlyList<SkippedPath> Missing);
