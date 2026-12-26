using System.Collections.Concurrent;
using System.Net.Sockets;

namespace BackSync.Core;

/// <summary>Tries whether another computer answers (A-WIN-1.P3).</summary>
public interface INetworkProbe
{
    /// <summary>Whether it accepts a connection now. It takes 2 seconds at most (R-PLC-003.C3).</summary>
    bool Answers(string host);
}

/// <summary>Connects to the port of Windows' file sharing and hangs up. Nothing is sent, and nobody signs in.</summary>
public sealed class NetworkProbe(int port = NetworkProbe.FileSharing) : INetworkProbe
{
    private const int FileSharing = 445;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(2);

    /// <inheritdoc/>
    public bool Answers(string host)
    {
        using var limit = new CancellationTokenSource(Limit);
        using var client = new TcpClient();
        try
        {
            // Waited for apart from the attempt, because looking up a name does not always end when it is told to.
            client.ConnectAsync(host, port, limit.Token).AsTask().WaitAsync(limit.Token).GetAwaiter().GetResult();
            return true;
        }
        catch (Exception e) when (e is SocketException or OperationCanceledException)
        {
            return false;
        }
    }
}

/// <summary>Reads network addresses such as \\nas\share\folder.</summary>
public static class NetworkPath
{
    internal const string Start = @"\\";

    /// <summary>
    /// The computer in the address. Null when the path is none, or leads to something that file sharing does not
    /// serve, such as a web folder (\\host@SSL\…): there is then nothing to probe.
    /// </summary>
    public static string? HostOf(string path) =>
        path.StartsWith(Start, StringComparison.Ordinal) && path[2..].Split('\\')[0] is { Length: > 0 } host
            && host is not ("?" or ".") && !host.Contains('@', StringComparison.Ordinal) ? host : null;

    /// <summary>The computer and the share, which is what one signs in to; null when the path has none.</summary>
    public static string? ShareOf(string path) =>
        HostOf(path) is { } host && path.Split('\\') is [_, _, _, { Length: > 0 } share, ..] ? $@"\\{host}\{share}" : null;
}

/// <summary>What the errors of Windows say about a place that cannot be opened (R-PLC-003.C6).</summary>
public static class AccessErrors
{
    private const int Win32 = unchecked((int)0x80070000);

    // Wrong or missing user name, password or permission, and accounts that may not sign in now:
    // ERROR_ACCESS_DENIED, _INVALID_PASSWORD, _SESSION_CREDENTIAL_CONFLICT, _NO_SUCH_LOGON_SESSION, _NO_SUCH_USER,
    // _WRONG_PASSWORD, _LOGON_FAILURE to _ACCOUNT_DISABLED, _LOGON_NOT_GRANTED, _LOGON_TYPE_NOT_GRANTED,
    // _PASSWORD_MUST_CHANGE, _ACCOUNT_LOCKED_OUT.
    private static readonly int[] SignIn = [5, 86, 1219, 1312, 1317, 1323, 1326, 1327, 1328, 1329, 1330, 1331, 1380, 1385, 1907, 1909];

    // ERROR_SMB1_NOT_AVAILABLE, ERROR_SMB_GUEST_LOGON_BLOCKED.
    private static readonly int[] BlockedByWindows = [384, 1272];

    // NTE_BAD_SIGNATURE: Windows asks for signed connections and the NAS cannot sign.
    private const int BadSignature = unchecked((int)0x80090006);

    /// <summary>Why the folder could not be opened; <see cref="PlaceState.Away"/> when the error is any other.</summary>
    public static PlaceState StateOf(Exception error, bool isNetwork)
    {
        if (!isNetwork)
        {
            return PlaceState.Away;
        }

        var code = (error.HResult & 0xFFFF0000) == (Win32 & 0xFFFF0000) ? error.HResult & 0xFFFF : 0;
        return error is UnauthorizedAccessException || SignIn.Contains(code) ? PlaceState.SignInNeeded
            : error.HResult == BadSignature || BlockedByWindows.Contains(code) ? PlaceState.Blocked
            : PlaceState.Away;
    }
}

/// <summary>
/// Looks at folders, but at one on a network only after its computer has answered, and never for longer than
/// 20 seconds (R-PLC-003.C4). Do not call it on the thread of the user interface.
/// </summary>
public sealed class NetworkFolders(IPlaceFolders folders, IDriveLetters letters, INetworkProbe probe, TimeProvider time)
    : IPlaceFolders
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    // The looks that took too long, by computer or letter. Windows cannot be told to give one up.
    private readonly ConcurrentDictionary<string, Task> _hanging = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public FolderLook Look(string folder)
    {
        var letter = folder is [_, ':', ..] ? folder[..2] : null;
        if (letter is not null && !letters.IsNetwork(letter))
        {
            return folders.Look(folder);
        }

        var address = letter is null ? folder : letters.NetworkAddress(letter);
        var host = address is null ? null : NetworkPath.HostOf(address);
        if (host is null && letter is null && !folder.StartsWith(NetworkPath.Start, StringComparison.Ordinal))
        {
            return folders.Look(folder);
        }

        // A letter that other software connects has no address: the look itself is the test then.
        var key = host ?? letter ?? folder;
        if ((host is not null && !probe.Answers(host)) || _hanging.TryGetValue(key, out var hanging) && !hanging.IsCompleted)
        {
            return new FolderLook(false);
        }

        var look = Task.Factory.StartNew(
            () => folders.Look(folder), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        try
        {
            return look.WaitAsync(Limit, time).GetAwaiter().GetResult();
        }
        catch (TimeoutException)
        {
            _hanging[key] = look;
            return new FolderLook(false);
        }
    }

    /// <inheritdoc/>
    public DriveMarkerLook LookAtDrive(string root) => folders.LookAtDrive(root);
}
