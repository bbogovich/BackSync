using System.Runtime.InteropServices;
using BackSync.Core;
using Microsoft.Win32.SafeHandles;

namespace BackSync.Windows;

/// <summary>Where the computer gets its power from, and a request that it stays awake (R-RUN-002.C6, R-RUN-001.C6).</summary>
public sealed class WindowsPower : IPower, IDisposable
{
    private const byte OnBattery = 0; // ACLineStatus: offline
    private const byte Unknown = 255;
    private const uint SimpleText = 1; // POWER_REQUEST_CONTEXT_SIMPLE_STRING
    private const int SystemRequired = 1; // PowerRequestSystemRequired

    private readonly Lock _lock = new();
    private readonly string _reason;
    private SafeFileHandle? _request;
    private bool _isAwake;
    private bool _isDisposed;

    /// <param name="reason">Why the computer is kept awake. "powercfg /requests" shows it.</param>
    public WindowsPower(string reason) => _reason = reason;

    /// <inheritdoc/>
    public event Action? Changed;

    /// <summary>What Windows did not do, for the log.</summary>
    public event Action<string>? Reported;

    /// <inheritdoc/>
    public PowerNow Now => GetSystemPowerStatus(out var status)
        ? new(status.Line != OnBattery, status.Percent == Unknown ? null : status.Percent)
        : new(IsOnMains: true);

    /// <summary>Windows said that something about the power has changed.</summary>
    public void Take() => Changed?.Invoke();

    /// <inheritdoc/>
    public void KeepAwake(bool isNeeded)
    {
        lock (_lock)
        {
            if (_isDisposed || isNeeded == _isAwake || (_request ??= Create()).IsInvalid)
            {
                return;
            }

            if (isNeeded ? PowerSetRequest(_request, SystemRequired) : PowerClearRequest(_request, SystemRequired))
            {
                _isAwake = isNeeded;
            }
            else
            {
                Report("Asking Windows to stay awake");
            }
        }
    }

    /// <summary>Closing the request ends it.</summary>
    public void Dispose()
    {
        lock (_lock)
        {
            _isDisposed = true;
            _request?.Dispose();
        }
    }

    private SafeFileHandle Create()
    {
        var context = new Reason { Flags = SimpleText, Text = _reason };
        var request = PowerCreateRequest(ref context);
        if (request.IsInvalid)
        {
            Report("Preparing to keep the computer awake");
        }

        return request;
    }

    private void Report(string what) => Reported?.Invoke($"{what} failed with error {Marshal.GetLastPInvokeError()}.");

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out PowerStatus status);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle PowerCreateRequest(ref Reason context);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PowerSetRequest(SafeFileHandle request, int type);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PowerClearRequest(SafeFileHandle request, int type);

    /// <summary>SYSTEM_POWER_STATUS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte Line;
        public byte Battery;
        public byte Percent;
        public byte Saver;
        public int LeftSeconds;
        public int FullSeconds;
    }

    /// <summary>
    /// REASON_CONTEXT with a simple text. The other form of its union is larger, so there is room for it at the end.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Reason
    {
        public uint Version;
        public uint Flags;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string Text;
        private readonly nint _more;
        private readonly nint _andMore;
        private readonly nint _last;
    }
}
