using System.Runtime.InteropServices;

namespace BackSync.Windows;

/// <summary>Lets one BackSync run per signed-in user; a second start calls the first (R-RUN-001.C4).</summary>
public sealed class SingleInstance : IDisposable
{
    private const uint AnyProcess = 0xFFFFFFFF;

    private readonly EventWaitHandle _called;
    private RegisteredWaitHandle? _listening;

    private SingleInstance(EventWaitHandle called) => _called = called;

    /// <summary>
    /// Returns null when an app of this name is running already in this session; that one has then been called.
    /// </summary>
    public static SingleInstance? TryStart(string name)
    {
        var called = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\" + name, out var isFirst);
        if (isFirst)
        {
            return new SingleInstance(called);
        }

        // This process was started by the user, so it may pass on the right to come to the front.
        _ = AllowSetForegroundWindow(AnyProcess);
        called.Set();
        called.Dispose();
        return null;
    }

    /// <summary>Runs the action, on a thread of the pool, each time the app is started again.</summary>
    public void Listen(Action onCalled) =>
        _listening = ThreadPool.RegisterWaitForSingleObject(
            _called, (_, _) => onCalled(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _listening?.Unregister(null);
        _called.Dispose();
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);
}
