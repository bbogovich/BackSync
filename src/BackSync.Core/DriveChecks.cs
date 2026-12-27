namespace BackSync.Core;

/// <summary>What is wrong with a copy (R-HLT-003.C3). The names are part of the layout of the store.</summary>
public enum DamageReason
{
    Missing,

    /// <summary>The drive could not read it, at two attempts.</summary>
    Unreadable,

    /// <summary>Its contents are not those that were written, though its size and time say so.</summary>
    Different,

    /// <summary>It has other contents than the original, and it is not known which of the two are right (C8).</summary>
    DiffersFromOriginal,

    /// <summary>The whole folder of a backup or of the checkpoints is not on the drive, though the drive is there.</summary>
    FolderMissing,

    /// <summary>The list of a checkpoint cannot be read, so nothing can be said about its files.</summary>
    ListUnreadable,
}

/// <summary>A copy that is not what it should be.</summary>
/// <param name="Part">The link of the backup, or the id of the checkpoint.</param>
/// <param name="Task">The name of the task that made the copy.</param>
/// <param name="TakenUtc">When the checkpoint was taken; null for a backup.</param>
/// <param name="Folder">The folder that the path is in, below the place on the drive; empty for a backup.</param>
/// <param name="Path">Empty when it is about the whole folder.</param>
public sealed record DamagedCopy(Guid Part, string Task, DateTime? TakenUtc, string Folder, string Path, DamageReason Reason)
{
    /// <summary>Whether "Copy them again" can do something about it: files of a checkpoint are only named (C5).</summary>
    public bool MayBeCopied =>
        TakenUtc is null && Reason is DamageReason.Missing or DamageReason.Unreadable or DamageReason.Different;
}

/// <summary>A check that has read everything (C2). It can have been stopped in between, so it has a start and an end.</summary>
/// <param name="Unjudged">Files that could not be compared, because they had been changed or were open.</param>
public sealed record CheckDone(DateTime StartedUtc, DateTime EndedUtc, int Files, long Bytes, int Damaged, int Unjudged);

/// <summary>How far the check of a drive or network place is, and what the last one found.</summary>
/// <param name="Target">The id of the drive or of the network place.</param>
public sealed record DriveCheck(Guid Target)
{
    /// <summary>When the check began that is not complete yet; null when there is none.</summary>
    public DateTime? StartedUtc { get; init; }

    /// <summary>The backup or checkpoint and the file up to which everything was read.</summary>
    public string Part { get; init; } = "";

    public string Path { get; init; } = "";

    /// <summary>The files that were compared so far.</summary>
    public int Files { get; init; }

    public long Bytes { get; init; }

    public int Unjudged { get; init; }

    /// <summary>All files, as far as that was known when it was written.</summary>
    public int TotalFiles { get; init; }

    public long TotalBytes { get; init; }

    public CheckDone? Last { get; init; }

    public DateTime? RemindedUtc { get; init; }
}

/// <summary>The SHA-256 of a file for which none was stored (C8), and what was known of it when it was read.</summary>
public sealed record FoundHash(Guid LinkId, BaselineEntry Known, string Hash);

/// <summary>Remembers the checks. It may be called from any thread.</summary>
public interface ICheckStore
{
    IReadOnlyList<DriveCheck> GetChecks();

    /// <summary>
    /// Writes how far a check is together with what it found since it was written last. Without a position it is a new
    /// one, and what the check before had found is forgotten.
    /// </summary>
    /// <param name="hashes">Each is stored only if the entry is still the one that was read.</param>
    void SaveCheck(DriveCheck check, IReadOnlyList<DamagedCopy> found, IReadOnlyList<FoundHash> hashes);

    void SaveCheckReminder(Guid target, DateTime remindedUtc);

    /// <summary>What the last check, or the one that is not complete yet, found and what was not copied since.</summary>
    IReadOnlyList<DamagedCopy> GetDamaged(Guid target);

    void RemoveDamaged(Guid target, DamagedCopy copy);
}

/// <summary>How far a check is (C2).</summary>
/// <param name="IsWaiting">Whether it waits for a run that needs the drive (C7).</param>
public sealed record CheckProgress(int Files, long Bytes, int TotalFiles, long TotalBytes, bool IsWaiting);

public enum CheckOutcome
{
    /// <summary>Everything was read.</summary>
    Complete,

    /// <summary>The user stopped it.</summary>
    Stopped,

    /// <summary>The drive is not there, or went away meanwhile.</summary>
    Away,

    /// <summary>The drive is let go so that it can be unplugged.</summary>
    LetGo,
}

/// <summary>What came of copying damaged files again.</summary>
public sealed record RepairResult(CheckOutcome Outcome, int Copied, IReadOnlyList<NotRestored> Left);

/// <summary>A drive or network place with backups or checkpoints on it.</summary>
/// <param name="Damaged">What was found and is still as it was found, as far as BackSync knows.</param>
public sealed record CheckTarget(Guid Id, string Name, DriveCheck State, IReadOnlyList<DamagedCopy> Damaged)
{
    /// <summary>A NAS or another shared folder, not a drive.</summary>
    public bool IsNetwork { get; init; }
}

/// <summary>Reads what is on a drive and compares it (R-HLT-003).</summary>
public interface IDriveChecker
{
    IReadOnlyList<CheckTarget> Read();

    /// <summary>
    /// The drives and network places that were not checked for 6 months, also those that are away. Each is named once
    /// until it has been checked. One that never was counts from its first backup or checkpoint task.
    /// </summary>
    IReadOnlyList<CheckTarget> TakeReminders();

    /// <summary>Checks the drive, or goes on where the last check was stopped (C4). It returns when it ends.</summary>
    CheckOutcome Check(Guid target, Action<CheckProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Copies damaged files of backups again from their originals, if these are unchanged (C5).</summary>
    RepairResult CopyAgain(Guid target, Action<RestoreProgress>? progress, CancellationToken cancellationToken);
}
