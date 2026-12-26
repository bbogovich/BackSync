using System.Runtime.InteropServices;
using BackSync.Core;

namespace BackSync.Windows;

/// <summary>Asks Windows for the room on a drive, also on another computer (A-WIN-1).</summary>
public sealed class WindowsDriveRoom : IDriveRoom
{
    /// <inheritdoc/>
    public DriveRoom? RoomOn(string folder) =>
        GetDiskFreeSpaceEx(Path.TrimEndingDirectorySeparator(folder) + "\\", out var free, out var size, out _)
            ? new DriveRoom((long)Math.Min(free, long.MaxValue), (long)Math.Min(size, long.MaxValue))
            : null;

    [DllImport("kernel32.dll", EntryPoint = "GetDiskFreeSpaceExW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceEx(string folder, out ulong freeForUser, out ulong size, out ulong free);
}
