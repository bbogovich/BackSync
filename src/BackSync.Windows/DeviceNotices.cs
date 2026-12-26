using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using BackSync.Core;

namespace BackSync.Windows;

/// <summary>
/// Passes on what Windows tells about partitions and the network (A-WIN-1.P2, P3). Partitions are told to the windows
/// at the top level only, so the app gives it the messages of one.
/// </summary>
public sealed class DeviceNotices : IDeviceNotices, IDisposable
{
    private const int DeviceChange = 0x219; // WM_DEVICECHANGE
    private const nint Arrival = 0x8000; // DBT_DEVICEARRIVAL
    private const nint RemoveComplete = 0x8004; // DBT_DEVICEREMOVECOMPLETE
    private const int VolumeType = 2; // DBT_DEVTYP_VOLUME
    private const int TypeField = 4; // in DEV_BROADCAST_HDR

    public DeviceNotices()
    {
        NetworkChange.NetworkAddressChanged += OnAddressChanged;
        NetworkChange.NetworkAvailabilityChanged += OnAvailabilityChanged;
    }

    /// <inheritdoc/>
    public event Action? PartitionsChanged;

    /// <inheritdoc/>
    public event Action? NetworkChanged;

    /// <summary>Takes a message that the window got. It never answers it.</summary>
    public void Take(int message, nint wParam, nint lParam)
    {
        // A memory card in its reader and a letter of the network are told in the same way; looking again does no harm.
        if (message == DeviceChange && wParam is Arrival or RemoveComplete && lParam != 0
            && Marshal.ReadInt32(lParam, TypeField) == VolumeType)
        {
            PartitionsChanged?.Invoke();
        }
    }

    public void Dispose()
    {
        // The events are static and would keep this in memory.
        NetworkChange.NetworkAddressChanged -= OnAddressChanged;
        NetworkChange.NetworkAvailabilityChanged -= OnAvailabilityChanged;
    }

    private void OnAddressChanged(object? sender, EventArgs e) => NetworkChanged?.Invoke();

    private void OnAvailabilityChanged(object? sender, NetworkAvailabilityEventArgs e) => NetworkChanged?.Invoke();
}
