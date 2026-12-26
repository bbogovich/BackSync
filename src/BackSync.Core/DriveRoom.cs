namespace BackSync.Core;

/// <summary>The room on a drive, in bytes.</summary>
public sealed record DriveRoom(long Free, long Size)
{
    private const long Gigabyte = 1L << 30;

    /// <summary>What BackSync leaves free: 1 GB or 1% of the drive, whichever is less (R-CPY-001.C7).</summary>
    public long KeptFree => Math.Min(Gigabyte, Size / 100);

    /// <summary>How much is missing to write <paramref name="bytes"/>; 0 when they fit.</summary>
    public long MissingFor(long bytes) => bytes == 0 ? 0 : Math.Max(0, bytes + KeptFree - Free);
}

/// <summary>What Windows knows about the room on a drive (A-WIN-1.K1).</summary>
public interface IDriveRoom
{
    /// <summary>The room on the drive that holds the folder, or null when it is not known.</summary>
    DriveRoom? RoomOn(string folder);

    /// <summary>The format of the drive that holds the folder, such as NTFS, or null when it is not known.</summary>
    string? FormatOf(string folder);
}
