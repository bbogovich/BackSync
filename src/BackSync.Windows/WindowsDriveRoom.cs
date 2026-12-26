using System.Runtime.InteropServices;
using BackSync.Core;

namespace BackSync.Windows;

/// <summary>Asks Windows for the room on a drive and its format, also on another computer (A-WIN-1).</summary>
public sealed class WindowsDriveRoom : IDriveRoom
{
    /// <inheritdoc/>
    public DriveRoom? RoomOn(string folder) =>
        GetDiskFreeSpaceEx(Path.TrimEndingDirectorySeparator(folder) + "\\", out var free, out var size, out _)
            ? new DriveRoom((long)Math.Min(free, long.MaxValue), (long)Math.Min(size, long.MaxValue))
            : null;

    /// <inheritdoc/>
    /// <remarks>For a folder in which another drive is mounted, it is the format of the drive with the letter.</remarks>
    public string? FormatOf(string folder) =>
        Path.GetPathRoot(folder) is { Length: > 0 } root ? Volumes.Format(Path.TrimEndingDirectorySeparator(root) + "\\") : null;

    [DllImport("kernel32.dll", EntryPoint = "GetDiskFreeSpaceExW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceEx(string folder, out ulong freeForUser, out ulong size, out ulong free);
}
