using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace BackSync.Windows;

/// <summary>The calls to kernel32.dll that more than one class of this library makes.</summary>
internal static class Kernel32
{
    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static extern SafeFileHandle CreateFile(
        string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeviceIoControl(
        SafeFileHandle device, uint code, nint input, int inputSize, [Out] int[] output, int outputSize, out int length,
        nint overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DeviceIoControl(
        SafeFileHandle device, uint code, byte[] input, int inputSize, [Out] byte[] output, int outputSize, out int length,
        nint overlapped);
}
