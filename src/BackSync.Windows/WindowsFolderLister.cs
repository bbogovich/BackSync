using System.Runtime.InteropServices;
using BackSync.Core;

namespace BackSync.Windows;

/// <summary>
/// Lists folders on Windows (A-WIN-1.P3), where not every reparse point is a link: OneDrive marks its folders and
/// files as reparse points too, also those that are on this computer.
/// </summary>
public sealed class WindowsFolderLister : FolderLister
{
    // Set in the tag of everything that stands for another file or folder: symbolic links, junctions, mounted volumes.
    private const uint NameSurrogate = 0x20000000;

    private static readonly nint InvalidHandle = -1;

    /// <inheritdoc/>
    protected override bool IsLink(string reparsePoint)
    {
        // This reads the entry in the folder above, so the file itself is not opened.
        var search = FindFirstFile(Extended(reparsePoint), out var found);
        if (search == InvalidHandle)
        {
            return true; // not known, so it is skipped and nothing is concluded from it
        }

        _ = FindClose(search);
        return (found.ReparseTag & NameSurrogate) != 0;
    }

    // With this prefix Windows takes paths longer than 260 characters, whatever its settings are.
    private static string Extended(string path) =>
        path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path
        : path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..]
        : @"\\?\" + path;

    [DllImport("kernel32.dll", EntryPoint = "FindFirstFileW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint FindFirstFile(string path, out FindData found);

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindClose(nint search);

    /// <summary>WIN32_FIND_DATAW, of which only dwReserved0 is needed: the tag of a reparse point.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 592)]
    private struct FindData
    {
        [FieldOffset(36)]
        public uint ReparseTag;
    }
}
