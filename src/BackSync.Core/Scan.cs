namespace BackSync.Core;

/// <summary>A file or folder below a place. The path is relative, with "/" between folders.</summary>
public sealed record FileEntry(
    string Path, bool IsFolder, long Size, DateTime ModifiedUtc, FileAttributes Attributes = default)
{
    /// <summary>Whether both are the same file with, as far as a listing tells, the same contents.</summary>
    internal bool IsSameFile(FileEntry other) =>
        (Path, IsFolder, Size, ModifiedUtc) == (other.Path, other.IsFolder, other.Size, other.ModifiedUtc);
}

/// <summary>Why a path was left as it is.</summary>
public enum SkipReason
{
    /// <summary>A folder that could not be listed; what is in it is not known.</summary>
    Unreadable,

    /// <summary>A link to another file or folder; links are not followed.</summary>
    Link,

    /// <summary>A file whose contents are not on this computer or drive; reading it would fetch them.</summary>
    OnlineOnly,

    /// <summary>A file on one side and a folder on the other.</summary>
    FileAndFolder,

    /// <summary>The copy could not be made.</summary>
    CopyFailed,

    /// <summary>Another program has the file open; it is tried again (R-CPY-001.C4).</summary>
    InUse,

    /// <summary>The drive has too little room left for the file (R-CPY-001.C7).</summary>
    NoRoom,

    /// <summary>Two names of one folder that <see cref="PathNames"/> takes for one.</summary>
    SameName,

    /// <summary>It changed after the scan; the next run deals with it (R-SYN-003.C1).</summary>
    ChangedSince,

    /// <summary>The file or folder could not be removed.</summary>
    RemoveFailed,

    /// <summary>Windows does not allow the name, so the file cannot be made (R-CPY-003.C1); <see cref="WindowsNames"/> says why.</summary>
    NameNotAllowed,

    /// <summary>A large file that waits until the computer is on mains power again (R-RUN-001.C6).</summary>
    SavesPower,

    /// <summary>The format of the drive cannot hold a file of this size (R-CPY-003.C5).</summary>
    TooLarge,
}

/// <summary>A path that was left as it is, and why.</summary>
public sealed record SkippedPath(string Path, SkipReason Reason);

/// <summary>What a place holds. A place that is missing or cannot be opened is not present, which is not the same as empty.</summary>
public sealed record ScanResult(bool IsPresent, IReadOnlyList<FileEntry> Entries, IReadOnlyList<SkippedPath> Skipped)
{
    /// <summary>Files that a copy which was cut off has left behind.</summary>
    public IReadOnlyList<string> Leftovers { get; init; } = [];

    /// <summary>What was left out because of its name. It is not touched, so the folder that holds it stays.</summary>
    public IReadOnlyList<string> LeftOut { get; init; } = [];

    /// <summary>The scan of a place that is missing or cannot be opened.</summary>
    public static ScanResult Absent { get; } = new(false, [], []);
}

/// <summary>Lists what a place holds (A-SCAN-1).</summary>
public interface IScanner
{
    /// <summary>Lists every file and folder below <paramref name="root"/>, without opening files.</summary>
    ScanResult Scan(string root, CancellationToken cancellationToken);

    /// <summary>What is at the path now, without opening it; null when nothing is. For a folder only that it is one.</summary>
    /// <remarks>It throws an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when that is not known.</remarks>
    FileEntry? Find(string root, string path);

    /// <summary>What a scan that starts now leaves out because of its name.</summary>
    LeaveOutRules LeaveOut => LeaveOutRules.Standard;

    /// <summary>Whether the place can be reached now.</summary>
    bool IsPresent(string root);
}
