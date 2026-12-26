using System.Runtime.InteropServices;
using BackSync.Core;

namespace BackSync.Windows;

/// <summary>Asks Windows what is behind a drive letter (A-WIN-1.P1). It needs no administrator rights.</summary>
public sealed class DriveLetters : IDriveLetters
{
    private const int NoError = 0;
    private const int MoreData = 234;

    /// <inheritdoc/>
    public bool IsNetwork(string letter) => new DriveInfo(letter).DriveType == DriveType.Network;

    /// <inheritdoc/>
    public string? NetworkAddress(string letter)
    {
        var length = 260;
        var address = new char[length];
        var error = WNetGetConnection(letter, address, ref length);
        if (error == MoreData)
        {
            address = new char[length]; // the length that is needed, as Windows has just reported
            error = WNetGetConnection(letter, address, ref length);
        }

        // Every other result means that there is no address, for example because the letter is a disk.
        return error == NoError ? new string(address).Split('\0', 2)[0] : null;
    }

    [DllImport("mpr.dll", EntryPoint = "WNetGetConnectionW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int WNetGetConnection(string localName, [Out] char[] remoteName, ref int length);
}
