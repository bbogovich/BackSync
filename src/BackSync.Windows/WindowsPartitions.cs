using System.ComponentModel;
using System.Runtime.InteropServices;
using BackSync.Core;
using Microsoft.Win32.SafeHandles;

namespace BackSync.Windows;

/// <summary>What Windows says about one drive letter.</summary>
/// <param name="Partition">Null when it cannot be read; <paramref name="Error"/> then says why.</param>
/// <param name="Bus">How the device is connected (STORAGE_BUS_TYPE), or null when Windows does not say.</param>
/// <param name="IsHotplug">Windows expects the device to be unplugged while the computer runs.</param>
/// <param name="IsExternal">BackSync treats it as an external drive.</param>
/// <param name="Error">What could not be read.</param>
public sealed record LetterDetails(
    string Root, Partition? Partition, int? Bus, bool IsHotplug, bool IsExternal, string? Error);

/// <summary>Lists the partitions with a letter (A-WIN-1.K1, P1). It needs no administrator rights.</summary>
public sealed class WindowsPartitions : IPartitions
{
    private const uint QueryProperty = 0x2D1400; // IOCTL_STORAGE_QUERY_PROPERTY
    private const uint GetHotplugInfo = 0x2D0C14; // IOCTL_STORAGE_GET_HOTPLUG_INFO
    private const int DeviceHotplugField = 6; // in STORAGE_HOTPLUG_INFO
    private const int LockedByBitLocker = unchecked((int)0x80310000); // FVE_E_LOCKED_VOLUME
    private const uint ShareReadAndWrite = 3;
    private const uint OpenExisting = 3;

    // FireWire, USB, SD card, memory card: STORAGE_BUS_TYPE.
    private static readonly int[] ExternalBuses = [4, 7, 12, 13];

    /// <inheritdoc/>
    public IReadOnlyList<Partition> GetExternal(IReadOnlyCollection<string> except) =>
        [.. Disks().Where(d => !except.Contains(d.Name, StringComparer.OrdinalIgnoreCase)).Select(Inspect).Where(l => l.IsExternal).Select(l => l.Partition).OfType<Partition>()];

    /// <inheritdoc/>
    /// <remarks>
    /// Windows gives each partition a new device name when it is connected. A card put into a reader that has its letter
    /// already changes nothing here; only the notice of Windows tells that.
    /// </remarks>
    public IReadOnlyList<string> GetMounted() => [.. Disks().Select(d => $"{d.Name} {DeviceOf(d.Name.TrimEnd('\\'))}")];

    /// <summary>All letters of disks, also of those in the computer.</summary>
    public static IReadOnlyList<LetterDetails> Inspect() => [.. Disks().Select(Inspect)];

    private static IEnumerable<DriveInfo> Disks() =>
        DriveInfo.GetDrives().Where(d => d.DriveType is DriveType.Fixed or DriveType.Removable);

    private static LetterDetails Inspect(DriveInfo drive)
    {
        var root = drive.Name;
        var errors = new List<string>();
        StorageDescriptor? device = null;
        var isHotplug = false;

        // Asking for no access at all is what makes it work without administrator rights.
        using (var handle = CreateFile(@"\\.\" + root.TrimEnd('\\'), 0, ShareReadAndWrite, 0, OpenExisting, 0, 0))
        {
            if (handle.IsInvalid)
            {
                errors.Add("Opening the device: " + LastError());
            }
            else
            {
                // STORAGE_PROPERTY_QUERY: all zero asks for the description of the device.
                if (Ask(handle, QueryProperty, new byte[12], 4096) is { } description)
                {
                    device = StorageDescriptor.Read(description);
                }
                else
                {
                    errors.Add("Asking for the description of the device: " + LastError());
                }

                isHotplug = Ask(handle, GetHotplugInfo, [], 8) is { Length: > DeviceHotplugField } info
                    && info[DeviceHotplugField] != 0;
            }
        }

        // A drive that says nothing about itself, but that can be removed, is an external one too.
        var isExternal = !root.Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase)
            && (isHotplug || (device is null ? drive.DriveType == DriveType.Removable : ExternalBuses.Contains(device.Bus)));
        Partition? partition = null;
        try
        {
            if (!drive.IsReady)
            {
                var isLocked = Serial(root) is null && Marshal.GetLastPInvokeError() == LockedByBitLocker;
                errors.Add(isLocked ? "BitLocker has locked it." : "It is empty or not ready: " + LastError());
                if (isLocked)
                {
                    partition = new Partition(root, "", "", device?.SerialNumber, device?.Model, "", 0) { IsLocked = true };
                }
            }
            else if (Serial(root) is { } serial)
            {
                partition = new Partition(
                    root, drive.VolumeLabel, serial, device?.SerialNumber, device?.Model, drive.DriveFormat, drive.TotalSize);
            }
            else
            {
                errors.Add("Asking for the serial number of the partition: " + LastError());
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            errors.Add(e.Message); // unplugged meanwhile, for example
        }

        return new LetterDetails(
            root, partition, device?.Bus, isHotplug, isExternal, errors.Count == 0 ? null : string.Join(" ", errors));
    }

    /// <summary>The number that the partition got when it was formatted, as Windows writes it.</summary>
    private static string? Serial(string root) =>
        GetVolumeInformation(root, null, 0, out var serial, out _, out _, null, 0)
            ? $"{serial >> 16:X4}-{serial & 0xFFFF:X4}"
            : null;

    /// <summary>The name of the device behind a letter such as E:, or nothing.</summary>
    private static string DeviceOf(string letter)
    {
        var name = new char[1024];
        return QueryDosDevice(letter, name, name.Length) == 0 ? "" : new string(name).Split('\0', 2)[0];
    }

    private static byte[]? Ask(SafeFileHandle device, uint question, byte[] input, int size)
    {
        var answer = new byte[size];
        return DeviceIoControl(device, question, input, input.Length, answer, answer.Length, out var length, 0)
            ? answer[..length]
            : null;
    }

    private static string LastError() => new Win32Exception(Marshal.GetLastPInvokeError()).Message;

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFile(
        string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        SafeFileHandle device, uint code, byte[] input, int inputSize, [Out] byte[] output, int outputSize, out int length,
        nint overlapped);

    [DllImport("kernel32.dll", EntryPoint = "QueryDosDeviceW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int QueryDosDevice(string letter, [Out] char[] name, int nameSize);

    [DllImport("kernel32.dll", EntryPoint = "GetVolumeInformationW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformation(
        string root, char[]? name, int nameSize, out uint serial, out uint longestName, out uint flags, char[]? format,
        int formatSize);
}
