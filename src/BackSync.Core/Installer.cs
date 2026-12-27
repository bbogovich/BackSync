namespace BackSync.Core;

/// <summary>What Windows and a running BackSync do for an installation (A-WIN-1).</summary>
public interface IProgramHost
{
    /// <summary>Whether a BackSync runs in this session, from whichever folder.</summary>
    bool IsRunning { get; }

    /// <summary>Whether Windows has BackSync in this user's list of installed apps.</summary>
    bool IsRegistered { get; }

    /// <summary>Asks the running one to stop as "Stop BackSync" does. It returns at once.</summary>
    void AskToEnd();

    void Start(string program, bool inTray);

    /// <summary>Puts BackSync into the user's list of installed apps and into the Start menu.</summary>
    void Register(string program, Version version, long bytes);

    /// <summary>Takes it out of both.</summary>
    void Unregister();

    /// <summary>Has the files on the list deleted once this program has ended.</summary>
    void DeleteLater(string folder, ProgramList files);
}

/// <summary>What can be done with the BackSync in a folder.</summary>
public enum InstallKind
{
    Install,
    Update,

    /// <summary>The same version is installed, or the program that asks is the installed one.</summary>
    Again,

    /// <summary>A newer version is installed; its data could not be read by this one.</summary>
    Newer,

    /// <summary>This is not a whole BackSync that can be installed.</summary>
    Incomplete,
}

public sealed record InstallOffer(InstallKind Kind, Version? Installed);

public enum InstallOutcome
{
    Done,

    /// <summary>The running BackSync did not stop in time, and nothing was changed.</summary>
    StillRunning,

    /// <summary>It did not work, and what was there before is there again.</summary>
    Failed,
}

/// <param name="Error">For the log.</param>
/// <param name="IsDataKept">Whether settings and history are still there, also when they were to be deleted.</param>
/// <param name="HasStarted">False when BackSync is installed and could not be started.</param>
public sealed record InstallResult(InstallOutcome Outcome, Exception? Error = null, bool IsDataKept = true, bool HasStarted = true);

/// <summary>Installs, updates and removes BackSync for this user (R-RUN-004).</summary>
/// <remarks>
/// The new version is copied beside the old one while that goes on working. Only then BackSync is stopped, and two renames
/// change one for the other; when anything fails, they are taken back.
/// </remarks>
public sealed class Installer
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(500);
    private const int StepsToEnd = 120; // a minute; stopping by itself takes no more than about 40 seconds
    private const int StepsToMove = 20;

    private readonly IProgramHost _host;
    private readonly IStartEntry _start;
    private readonly string _source;
    private readonly string _folder;
    private readonly Action _deleteData;
    private readonly Action<TimeSpan> _wait;
    private readonly Action<string, string> _move;

    /// <param name="source">The folder that this program was started from.</param>
    /// <param name="folder">Where the installed program belongs.</param>
    /// <param name="deleteData">Deletes BackSync's settings and history.</param>
    public Installer(
        IProgramHost host, IStartEntry start, string source, string folder, Action deleteData, Action<TimeSpan>? wait = null, Action<string, string>? move = null)
    {
        (_host, _start, _deleteData) = (host, start, deleteData);
        (_source, _folder) = (Path.TrimEndingDirectorySeparator(Path.GetFullPath(source)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)));
        (_wait, _move) = (wait ?? Thread.Sleep, move ?? Directory.Move);
    }

    /// <summary>Where the installed BackSync.exe is, or would be.</summary>
    public string Program => Path.Combine(_folder, ProgramList.ProgramName);

    /// <summary>Whether the program that asks is the installed one, which cannot put itself in its own place.</summary>
    public bool IsInPlace => string.Equals(_source, _folder, StringComparison.OrdinalIgnoreCase);

    private string Fresh => _folder + ".new";

    private string Old => _folder + ".old";

    /// <summary>What the BackSync in the source folder can do here. It changes nothing.</summary>
    public InstallOffer Look()
    {
        var installed = (ProgramList.Read(_folder) ?? ProgramList.Read(Old))?.Version;
        if (IsInPlace)
        {
            return new(InstallKind.Again, installed);
        }

        if (ProgramList.Read(_source) is not { } files || !files.All.All(f => File.Exists(In(_source, f))))
        {
            return new(InstallKind.Incomplete, installed);
        }

        return new(
            installed is null ? InstallKind.Install
            : files.Version > installed ? InstallKind.Update
            : files.Version == installed ? InstallKind.Again
            : InstallKind.Newer,
            installed);
    }

    /// <summary>Installs the BackSync in the source folder, or puts it in the place of the one that is there.</summary>
    public InstallResult Install(IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        if (Look().Kind is InstallKind.Newer or InstallKind.Incomplete || IsInPlace)
        {
            return new(InstallOutcome.Failed);
        }

        var files = ProgramList.Read(_source)!;
        bool isFirst;
        try
        {
            Tidy(files);
            isFirst = !_host.IsRegistered && !Directory.Exists(_folder);
            Copy(files, progress, cancel);
        }
        catch (Exception e)
        {
            EraseFresh();
            return new(InstallOutcome.Failed, e);
        }

        var wasRunning = _host.IsRunning;
        if (!End())
        {
            EraseFresh();
            return new(InstallOutcome.StillRunning);
        }

        try
        {
            Exchange(files, isFirst);
        }
        catch (Exception e)
        {
            EraseFresh();
            return new(InstallOutcome.Failed, wasRunning ? Try(() => _host.Start(Program, inTray: true), e) : e);
        }

        // From here on the new version is installed; what is left over is taken away now or by the next update.
        var error = Try(() => Tidy(files));
        var notStarted = isFirst || wasRunning ? Try(() => _host.Start(Program, inTray: !isFirst)) : null;
        return new(InstallOutcome.Done, notStarted ?? error, HasStarted: notStarted is null);
    }

    /// <summary>Takes the installed BackSync away. Backups, and what BackSync wrote beside them, are not looked at.</summary>
    /// <param name="withData">Whether the user wants settings and history deleted too.</param>
    public InstallResult Remove(bool withData)
    {
        var wasRunning = _host.IsRunning;
        if (!End())
        {
            return new(InstallOutcome.StillRunning);
        }

        try
        {
            _start.Delete();
        }
        catch (Exception e)
        {
            return new(InstallOutcome.Failed, wasRunning ? Try(() => _host.Start(Program, inTray: true), e) : e);
        }

        var notDeleted = withData ? Try(_deleteData) : null;
        var isDataKept = !withData || notDeleted is not null;
        try
        {
            _host.Unregister();
        }
        catch (Exception e)
        {
            return new(InstallOutcome.Failed, e, isDataKept);
        }

        var error = ProgramList.Read(_folder) is { } files ? Try(() => _host.DeleteLater(_folder, files), notDeleted) : notDeleted;
        return new(InstallOutcome.Done, error, isDataKept);
    }

    private static string In(string folder, string file) => Path.Combine(folder, file.Replace('/', Path.DirectorySeparatorChar));

    private static Exception? Try(Action action, Exception? before = null)
    {
        try
        {
            action();
            return before;
        }
        catch (Exception e)
        {
            return before ?? e;
        }
    }

    private void Copy(ProgramList files, IProgress<double>? progress, CancellationToken cancel)
    {
        string[] all = [.. files.All];
        for (var i = 0; i < all.Length; i++)
        {
            cancel.ThrowIfCancellationRequested();
            var to = In(Fresh, all[i]);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(In(_source, all[i]), to);
            progress?.Report((i + 1.0) / all.Length);
        }

        cancel.ThrowIfCancellationRequested();
    }

    /// <summary>Asks a running BackSync to stop and waits for it. It is never ended by force.</summary>
    private bool End()
    {
        if (_host.IsRunning)
        {
            _host.AskToEnd();
        }

        for (var i = 0; _host.IsRunning; i++)
        {
            if (i == StepsToEnd)
            {
                return false;
            }

            _wait(Step);
        }

        return true;
    }

    /// <summary>Puts the new version in the place of the old one, or throws with the old one back in its place.</summary>
    private void Exchange(ProgramList files, bool isFirst)
    {
        var before = ProgramList.Read(_folder);
        var (hadOld, wasRegistered, command) = (Directory.Exists(_folder), _host.IsRegistered, _start.Command);
        var (isAway, isIn) = (false, false);
        try
        {
            if (hadOld)
            {
                Move(_folder, Old);
                isAway = true;
            }

            Move(Fresh, _folder);
            isIn = true;
            _host.Register(Program, files.Version, SizeOf(files));

            // Off stays off: only the first installation switches it on, and later only an entry with another path is put right.
            var right = StartWithWindows.CommandFor(Program);
            if (isFirst || (command is not null && command != right))
            {
                _start.Write(right);
            }
        }
        catch (Exception)
        {
            if (isIn)
            {
                Move(_folder, Fresh);
            }

            if (isAway)
            {
                Move(Old, _folder);
            }

            if (isIn)
            {
                _ = Try(() =>
                {
                    if (wasRegistered && before is not null)
                    {
                        _host.Register(Program, before.Version, SizeOf(before));
                    }
                    else if (!wasRegistered)
                    {
                        _host.Unregister();
                    }
                });
                _ = Try(() => PutBack(command));
            }

            throw;
        }
    }

    private void PutBack(string? command)
    {
        if (_start.Command == command)
        {
            return;
        }

        if (command is null)
        {
            _start.Delete();
        }
        else
        {
            _start.Write(command);
        }
    }

    /// <summary>A virus scanner can hold a file of a program that has just ended, so a rename is tried for some seconds.</summary>
    private void Move(string from, string to)
    {
        for (var i = 1; ; i++)
        {
            try
            {
                _move(from, to);
                return;
            }
            catch (Exception e) when (i < StepsToMove && e is IOException or UnauthorizedAccessException)
            {
                _wait(Step);
            }
        }
    }

    private long SizeOf(ProgramList files) => files.All.Select(f => new FileInfo(In(_folder, f))).Where(f => f.Exists).Sum(f => f.Length);

    /// <summary>Puts in order what this or an earlier installation left, also one that was cut off.</summary>
    private void Tidy(ProgramList files)
    {
        if (Directory.Exists(Fresh))
        {
            Directory.Delete(Fresh, true); // only ever holds copies
        }

        if (!Directory.Exists(Old))
        {
            return;
        }

        if (!Directory.Exists(_folder))
        {
            Move(Old, _folder);
            return;
        }

        var ours = files.All.Concat(ProgramList.Read(Old)?.All ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.GetFiles(Old, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(Old, file).Replace(Path.DirectorySeparatorChar, '/');
            if (ours.Contains(name))
            {
                continue;
            }

            var to = In(_folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            for (var i = 2; File.Exists(to); i++)
            {
                to = In(_folder, $"{name} ({i})");
            }

            File.Move(file, to);
        }

        Directory.Delete(Old, true);
    }

    private void EraseFresh() => _ = Try(() =>
    {
        if (Directory.Exists(Fresh))
        {
            Directory.Delete(Fresh, true);
        }
    });
}
