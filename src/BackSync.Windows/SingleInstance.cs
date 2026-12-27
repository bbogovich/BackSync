using System.Runtime.InteropServices;

namespace BackSync.Windows;

/// <summary>Lets one BackSync run per signed-in user; a second start calls the first (R-RUN-001.C4), and an update asks it to end (R-RUN-004.C3).</summary>
public sealed class SingleInstance : IDisposable
{
    private const uint AnyProcess = 0xFFFFFFFF;

    private readonly EventWaitHandle _called;
    private readonly EventWaitHandle _end;
    private RegisteredWaitHandle? _listening;
    private RegisteredWaitHandle? _listeningForEnd;

    private SingleInstance(EventWaitHandle called, EventWaitHandle end) => (_called, _end) = (called, end);

    /// <summary>Returns null when an app of this name is running already in this session.</summary>
    /// <param name="callsFirst">Whether that one is then called to show itself. Not when it was Windows that started this one.</param>
    public static SingleInstance? TryStart(string name, bool callsFirst = true)
    {
        // Before the other one, so that an app that can be seen to run can also be asked to end.
        var end = new EventWaitHandle(false, EventResetMode.AutoReset, EndOf(name));
        var called = new EventWaitHandle(false, EventResetMode.AutoReset, NameOf(name), out var isFirst);
        if (isFirst)
        {
            return new SingleInstance(called, end);
        }

        if (callsFirst)
        {
            // This process was started by the user, so it may pass on the right to come to the front.
            _ = AllowSetForegroundWindow(AnyProcess);
            called.Set();
        }

        called.Dispose();
        end.Dispose();
        return null;
    }

    /// <summary>Whether an app of this name runs in this session.</summary>
    public static bool IsRunning(string name)
    {
        try
        {
            var isRunning = EventWaitHandle.TryOpenExisting(NameOf(name), out var called);
            called?.Dispose();
            return isRunning;
        }
        catch (UnauthorizedAccessException)
        {
            return true; // it was started as administrator, and this one was not
        }
    }

    /// <summary>Asks the app of this name to end. It returns at once, and does nothing when none runs.</summary>
    public static void AskToEnd(string name)
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting(EndOf(name), out var end))
            {
                end.Set();
                end.Dispose();
            }
        }
        catch (UnauthorizedAccessException)
        {
            // It was started as administrator: it goes on running, which the user is told.
        }
    }

    /// <summary>Runs the actions, on a thread of the pool, each time the app is started again and when it is asked to end.</summary>
    public void Listen(Action onCalled, Action? onEnd = null)
    {
        _listening = Wait(_called, onCalled);
        _listeningForEnd = onEnd is null ? null : Wait(_end, onEnd);
    }

    public void Dispose()
    {
        _listening?.Unregister(null);
        _listeningForEnd?.Unregister(null);
        _called.Dispose();
        _end.Dispose();
    }

    private static string NameOf(string name) => @"Local\" + name;

    private static string EndOf(string name) => NameOf(name) + ".End";

    private static RegisteredWaitHandle Wait(EventWaitHandle signal, Action action) =>
        ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => action(), null, Timeout.Infinite, executeOnlyOnce: false);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);
}
