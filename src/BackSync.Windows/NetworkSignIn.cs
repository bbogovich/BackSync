using System.Runtime.InteropServices;
using BackSync.Core;

namespace BackSync.Windows;

/// <summary>
/// Opens the sign-in of Windows for a NAS. BackSync never sees the password; whether Windows keeps it is what the user
/// chooses there (R-PLC-003.C7).
/// </summary>
public static class NetworkSignIn
{
    private const int DiskType = 1; // RESOURCETYPE_DISK
    private const int AskTheUser = 0x8 | 0x10; // CONNECT_INTERACTIVE, CONNECT_PROMPT
    private const int NoError = 0;

    /// <summary>Waits until the user is done. It is not for the thread of the user interface.</summary>
    /// <param name="folder">A network address, or a path with a letter that has one.</param>
    /// <param name="owner">The window that the sign-in belongs to, or 0.</param>
    /// <returns>Null when it worked, else the number of the error; 1223 when the user cancelled.</returns>
    public static int? Ask(string folder, nint owner)
    {
        var address = folder is [_, ':', ..] ? new DriveLetters().NetworkAddress(folder[..2]) : folder;
        if (address is null || NetworkPath.ShareOf(address) is not { } share)
        {
            return 67; // ERROR_BAD_NET_NAME: there is nothing to sign in to
        }

        var resource = new NetResource { Type = DiskType, RemoteName = share };
        var error = WNetAddConnection3(owner, ref resource, null, null, AskTheUser);
        return error == NoError ? null : error;
    }

    [DllImport("mpr.dll", EntryPoint = "WNetAddConnection3W", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WNetAddConnection3(
        nint owner, ref NetResource resource, string? password, string? userName, int flags);

    // NETRESOURCEW
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NetResource
    {
        public int Scope;
        public int Type;
        public int DisplayType;
        public int Usage;
        public string? LocalName;
        public string? RemoteName;
        public string? Comment;
        public string? Provider;
    }
}
