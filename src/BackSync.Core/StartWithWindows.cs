namespace BackSync.Core;

/// <summary>What Windows keeps about programs that start when this user signs in (A-WIN-1).</summary>
public interface IStartEntry
{
    /// <summary>What Windows starts for BackSync, or null when there is nothing.</summary>
    string? Command { get; }

    /// <summary>What Windows has noted about the user's own switch in its settings, or null.</summary>
    byte[]? Switch { get; }

    void Write(string command);

    void Delete();
}

/// <summary>Whether BackSync starts with Windows, as it really is.</summary>
public enum StartState
{
    On,
    Off,

    /// <summary>There is an entry, and the user has switched it off in the settings of Windows.</summary>
    OffInWindows,

    /// <summary>The entry starts something else than the installed BackSync.</summary>
    Elsewhere,

    /// <summary>The entry names a program that is not there any more, so nothing starts.</summary>
    Lost,
}

/// <summary>Starting with Windows, for this user (R-RUN-001.C1).</summary>
/// <remarks>
/// The entry is the only memory, so what is shown is what Windows does. It is written by the first installation and by the
/// user's own click, never at a start. The user's switch in Windows is read and never written.
/// </remarks>
public sealed class StartWithWindows
{
    /// <summary>What tells a start by Windows from one by the user.</summary>
    public const string InTray = "--tray";

    private readonly IStartEntry _entry;
    private readonly string _program;
    private readonly Func<string, bool> _exists;

    /// <param name="program">Where the installed BackSync.exe is, or would be.</param>
    /// <param name="running">The program that runs now.</param>
    public StartWithWindows(IStartEntry entry, string program, string? running, Func<string, bool>? exists = null)
    {
        (_entry, _program, _exists) = (entry, program, exists ?? File.Exists);
        CanChange = running is not null && string.Equals(Path.GetFullPath(running), Path.GetFullPath(program), StringComparison.OrdinalIgnoreCase);
        Refresh();
    }

    public StartState State { get; private set; }

    /// <summary>Only the installed BackSync may change it: a copy in another folder would leave an entry behind that leads nowhere.</summary>
    public bool CanChange { get; }

    /// <summary>What the entry starts, or null.</summary>
    public string? Target { get; private set; }

    /// <summary>The command for a program, with the path quoted, as it can contain spaces.</summary>
    public static string CommandFor(string program) => $"\"{program}\" {InTray}";

    /// <summary>Looks again at what Windows has.</summary>
    public void Refresh()
    {
        var command = _entry.Command;
        Target = command is null ? null : TargetOf(command);
        State = command is null ? StartState.Off
            : IsOff(_entry.Switch) ? StartState.OffInWindows
            : !_exists(Target!) ? StartState.Lost
            : string.Equals(command, CommandFor(_program), StringComparison.OrdinalIgnoreCase) ? StartState.On
            : StartState.Elsewhere;
    }

    /// <summary>The user switches it on or off here.</summary>
    public void Change(bool isOn)
    {
        if (!CanChange)
        {
            throw new InvalidOperationException("Only the installed program may change this.");
        }

        if (isOn)
        {
            _entry.Write(CommandFor(_program));
        }
        else
        {
            _entry.Delete();
        }

        Refresh();
    }

    /// <summary>Windows notes the switch in the lowest bit of the first byte; without a note it is on.</summary>
    /// <remarks>Microsoft does not document this. It is only read, and what is not understood counts as on.</remarks>
    private static bool IsOff(byte[]? noted) => noted is [var first, ..] && (first & 1) == 1;

    private static string TargetOf(string command)
    {
        var text = command.Trim();
        if (text.StartsWith('"'))
        {
            var end = text.IndexOf('"', 1);
            return end < 0 ? text[1..] : text[1..end];
        }

        var program = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return program < 0 ? text : text[..(program + 4)];
    }
}
