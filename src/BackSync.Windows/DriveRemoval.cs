using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using BackSync.Core;
using Microsoft.Win32.SafeHandles;

namespace BackSync.Windows;

/// <summary>
/// Has Windows let go of a drive, and passes on when somebody else asks for that (R-PLC-004). It needs no
/// administrator rights.
/// </summary>
/// <remarks>
/// Windows asks before a removal only those who have registered a handle that is open on the drive, and that handle
/// keeps the drive in use until it is closed. So a drive is watched only while BackSync works on it, or watches a
/// folder there for changes.
/// </remarks>
public sealed class DriveRemoval : IDriveRemoval
{
    private const int DeviceChange = 0x219; // WM_DEVICECHANGE
    private const nint QueryRemove = 0x8001; // DBT_DEVICEQUERYREMOVE
    private const nint QueryRemoveFailed = 0x8002; // DBT_DEVICEQUERYREMOVEFAILED
    private const nint RemoveComplete = 0x8004; // DBT_DEVICEREMOVECOMPLETE
    private const int HandleType = 6; // DBT_DEVTYP_HANDLE
    private const int TypeField = 4; // in DEV_BROADCAST_HDR
    private const int Granted = 1; // TRUE

    private const uint GetDeviceNumber = 0x2D1080; // IOCTL_STORAGE_GET_DEVICE_NUMBER
    private const uint ShareReadAndWrite = 3;
    private const uint OpenExisting = 3;

    private const int Success = 0; // CR_SUCCESS
    private const int BufferSmall = 0x1A; // CR_BUFFER_SMALL
    private const int Removable = 4; // CM_DEVCAP_REMOVABLE
    private const int LongestName = 260; // MAX_PATH

    private static readonly Guid DiskInterface = new("53f56307-b6bf-11d0-94f2-00a0c91efb8b"); // GUID_DEVINTERFACE_DISK
    private static readonly PropertyKey InstanceId = new(new("78c34fc8-104a-4aca-9ea4-524d52996e57"), 256); // DEVPKEY_Device_InstanceId
    private static readonly PropertyKey Capabilities = new(new("a45c254e-df1c-4efd-8020-67d146a850e0"), 17); // DEVPKEY_Device_Capabilities

    private readonly ConcurrentDictionary<nint, Registration> _registrations = [];

    /// <inheritdoc/>
    public event Action<string>? Announced;

    /// <inheritdoc/>
    public event Action<string>? Cancelled;

    /// <summary>What Windows answered when it did not let go of a drive, and other problems, for the log.</summary>
    public event Action<string, Exception?>? Reported;

    /// <summary>The window whose messages are given to <see cref="Take"/>. Until it is set, nothing can be watched.</summary>
    public nint Window { get; set; }

    /// <summary>Takes a message that the window got. Returns the answer to it, or null when it is for somebody else.</summary>
    public nint? Take(int message, nint wParam, nint lParam)
    {
        if (message != DeviceChange || wParam is not (QueryRemove or QueryRemoveFailed or RemoveComplete) || lParam == 0
            || Marshal.ReadInt32(lParam, TypeField) != HandleType
            || !_registrations.TryGetValue(Marshal.PtrToStructure<HandleNotice>(lParam).Notification, out var registration))
        {
            return null;
        }

        try
        {
            if (wParam == QueryRemove)
            {
                registration.IsAsked = true;
                Announced?.Invoke(registration.Root);
            }
            else if (wParam == QueryRemoveFailed)
            {
                Cancelled?.Invoke(registration.Root);
            }
        }
        catch (Exception e)
        {
            Reported?.Invoke($"Letting go of {registration.Root} failed.", e); // Windows still waits for the answer
        }

        registration.Device.Dispose();
        if (wParam != QueryRemove)
        {
            Forget(registration);
        }

        return Granted;
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> PartitionsWith(string root) =>
        NumberOf(DeviceOf(root)) is not { } number ? [root]
            : [.. DriveInfo.GetDrives()
                .Where(d => d.DriveType is DriveType.Fixed or DriveType.Removable && NumberOf(DeviceOf(d.Name)) == number)
                .Select(d => d.Name)];

    /// <inheritdoc/>
    public bool Eject(string root)
    {
        if (NumberOf(DeviceOf(root)) is not { } number || DiskWith(number) is not { } disk)
        {
            Reported?.Invoke($"The device of {root} was not found, so Windows was not asked to let go of it.", null);
            return false;
        }

        // The disk is a part of what was plugged in, and Windows lets go of the whole. Where it is not, the disk itself.
        var device = CM_Get_Parent(out var parent, disk, 0) == Success && IsRemovable(parent) ? parent : disk;

        // With room for the name of who refuses, Windows shows no message of its own.
        var name = new char[LongestName];
        var result = CM_Request_Device_Eject(device, out var refusal, name, name.Length, 0);
        if (result == Success && refusal == 0)
        {
            return true;
        }

        // The name can be that of a program or a file, so it is not noted.
        Reported?.Invoke($"Windows did not let go of {root}: result {result}, reason {refusal}.", null);
        return false;
    }

    /// <inheritdoc/>
    public IDisposable? Watch(string root)
    {
        if (Window == 0)
        {
            return null;
        }

        var device = Open(DeviceOf(root));
        if (device.IsInvalid)
        {
            device.Dispose();
            return null;
        }

        var filter = new HandleNotice
        {
            Size = Marshal.SizeOf<HandleNotice>(), DeviceType = HandleType, Handle = device.DangerousGetHandle(),
        };
        var notification = RegisterDeviceNotification(Window, ref filter, 0); // DEVICE_NOTIFY_WINDOW_HANDLE
        if (notification == 0)
        {
            Reported?.Invoke($"Watching {root} failed with error {Marshal.GetLastPInvokeError()}.", null);
            device.Dispose();
            return null;
        }

        return _registrations[notification] = new Registration(this, root, device, notification);
    }

    private void Forget(Registration registration)
    {
        if (_registrations.TryRemove(registration.Notification, out _))
        {
            UnregisterDeviceNotification(registration.Notification);
        }
    }

    /// <summary>The disk with this number, as the device tree of Windows knows it.</summary>
    private static uint? DiskWith((int Type, int Number) number)
    {
        foreach (var path in DiskPaths())
        {
            if (NumberOf(path) == number
                && Property((byte[]? buffer, ref int size) =>
                    CM_Get_Device_Interface_Property(path, in InstanceId, out _, buffer, ref size, 0)) is { } id
                && CM_Locate_DevNode(out var disk, TextOf(MemoryMarshal.Cast<byte, char>(id)), 0) == Success)
            {
                return disk;
            }
        }

        return null;
    }

    private static string[] DiskPaths()
    {
        while (true)
        {
            if (CM_Get_Device_Interface_List_Size(out var length, in DiskInterface, null, 0) != Success)
            {
                return [];
            }

            var paths = new char[length];
            var result = CM_Get_Device_Interface_List(in DiskInterface, null, paths, length, 0);
            if (result != BufferSmall) // otherwise a disk was connected in between
            {
                return result == Success ? new string(paths).Split('\0', StringSplitOptions.RemoveEmptyEntries) : [];
            }
        }
    }

    private static bool IsRemovable(uint device) =>
        Property((byte[]? buffer, ref int size) => CM_Get_DevNode_Property(device, in Capabilities, out _, buffer, ref size, 0))
            is { Length: >= sizeof(int) } value && (BitConverter.ToInt32(value) & Removable) != 0;

    private static byte[]? Property(AskProperty ask)
    {
        var size = 0;
        if (ask(null, ref size) != BufferSmall)
        {
            return null;
        }

        var value = new byte[size];
        return ask(value, ref size) == Success ? value : null;
    }

    /// <summary>The kind and number of the device, which all its partitions share, or null when Windows does not say.</summary>
    private static (int Type, int Number)? NumberOf(string path)
    {
        using var device = Open(path);
        var answer = new int[3]; // STORAGE_DEVICE_NUMBER: type, number, partition
        return !device.IsInvalid
            && DeviceIoControl(device, GetDeviceNumber, 0, 0, answer, answer.Length * sizeof(int), out _, 0)
                ? (answer[0], answer[1])
                : null;
    }

    private static string DeviceOf(string root) => @"\\.\" + root.TrimEnd('\\');

    // Asking for no access at all is what makes it work without administrator rights.
    private static SafeFileHandle Open(string path) => CreateFile(path, 0, ShareReadAndWrite, 0, OpenExisting, 0, 0);

    private static string TextOf(ReadOnlySpan<char> text) =>
        new(text.IndexOf('\0') is >= 0 and var end ? text[..end] : text);

    private delegate int AskProperty(byte[]? buffer, ref int size);

    private sealed class Registration(DriveRemoval owner, string root, SafeFileHandle device, nint notification) : IDisposable
    {
        private volatile bool _isAsked;

        public string Root => root;

        public SafeFileHandle Device => device;

        public nint Notification => notification;

        /// <summary>Windows has asked, and tells later what became of it.</summary>
        public bool IsAsked
        {
            get => _isAsked;
            set => _isAsked = value;
        }

        public void Dispose()
        {
            device.Dispose();
            if (!IsAsked)
            {
                owner.Forget(this);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HandleNotice // DEV_BROADCAST_HANDLE
    {
        public int Size;
        public int DeviceType;
        public int Reserved;
        public nint Handle;
        public nint Notification;
        public Guid Event;
        public int NameOffset;
        public byte Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct PropertyKey(Guid category, uint number) // DEVPROPKEY
    {
        public readonly Guid Category = category;
        public readonly uint Number = number;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFile(
        string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        SafeFileHandle device, uint code, nint input, int inputSize, [Out] int[] output, int outputSize, out int length,
        nint overlapped);

    [DllImport("user32.dll", EntryPoint = "RegisterDeviceNotificationW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint RegisterDeviceNotification(nint window, ref HandleNotice filter, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterDeviceNotification(nint notification);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_List_SizeW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_Device_Interface_List_Size(out int length, in Guid kind, string? device, uint flags);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_ListW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_Device_Interface_List(
        in Guid kind, string? device, [Out] char[] paths, int length, uint flags);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_PropertyW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_Device_Interface_Property(
        string path, in PropertyKey key, out uint type, [Out] byte[]? buffer, ref int size, uint flags);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_PropertyW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_DevNode_Property(
        uint device, in PropertyKey key, out uint type, [Out] byte[]? buffer, ref int size, uint flags);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Locate_DevNodeW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Locate_DevNode(out uint device, string id, uint flags);

    [DllImport("cfgmgr32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_Parent(out uint parent, uint device, uint flags);

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Request_Device_EjectW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Request_Device_Eject(
        uint device, out int refusal, [Out] char[] name, int nameLength, uint flags);
}
