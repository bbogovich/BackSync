using System.Runtime.InteropServices;

namespace BackSync.Windows;

/// <summary>Asks Windows about a partition or a shared folder, by its root with "\" at the end (A-WIN-1).</summary>
internal static class Volumes
{
    private const int LongestFormat = 261; // MAX_PATH + 1

    /// <summary>The number that the partition got when it was formatted, as Windows writes it.</summary>
    public static string? Serial(string root) =>
        GetVolumeInformation(root, null, 0, out var serial, out _, out _, null, 0)
            ? $"{serial >> 16:X4}-{serial & 0xFFFF:X4}"
            : null;

    /// <summary>The name of the format, such as NTFS or FAT32; null when Windows does not say.</summary>
    public static string? Format(string root)
    {
        var format = new char[LongestFormat];
        return GetVolumeInformation(root, null, 0, out _, out _, out _, format, format.Length)
            ? new string(format).Split('\0', 2)[0]
            : null;
    }

    [DllImport("kernel32.dll", EntryPoint = "GetVolumeInformationW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformation(
        string root, char[]? name, int nameSize, out uint serial, out uint longestName, out uint flags, [Out] char[]? format,
        int formatSize);
}
