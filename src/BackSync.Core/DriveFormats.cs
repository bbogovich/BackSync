namespace BackSync.Core;

/// <summary>What the formats of drives can hold (R-CPY-003.C2).</summary>
public static class DriveFormats
{
    /// <summary>
    /// The size of the largest file: just under 4 GB for FAT and FAT32, and no limit that a file reaches for NTFS and
    /// exFAT. A format that is not known has none either: a copy that fails is reported, one refused wrongly never comes.
    /// </summary>
    /// <remarks>https://learn.microsoft.com/en-us/windows/win32/fileio/filesystem-functionality-comparison</remarks>
    public static long LargestFile(string? format) =>
        format?.StartsWith("FAT", StringComparison.OrdinalIgnoreCase) == true ? uint.MaxValue : long.MaxValue;
}
