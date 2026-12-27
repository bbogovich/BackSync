using System.Diagnostics;
using System.Runtime.InteropServices;
using BackSync.Core;
using Microsoft.Win32;

namespace BackSync.Windows;

/// <summary>The list of installed apps, the Start menu and the running BackSync, all for this user only (A-WIN-1).</summary>
/// <remarks>Disposing it, when the app ends, starts what deletes the program.</remarks>
public sealed class ProgramHost(string instance) : IProgramHost, IDisposable
{
    private const string AppName = "BackSync";
    private const string Listed = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppName;
    private const string Place = "BACKSYNC_FOLDER";

    private readonly string _shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk");
    private ProcessStartInfo? _deletion;

    public bool IsRunning => SingleInstance.IsRunning(instance);

    public bool IsRegistered
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(Listed);
            return key is not null;
        }
    }

    public void AskToEnd() => SingleInstance.AskToEnd(instance);

    public void Start(string program, bool inTray)
    {
        var start = new ProcessStartInfo(program) { WorkingDirectory = Path.GetDirectoryName(program)! };
        if (inTray)
        {
            start.ArgumentList.Add(StartWithWindows.InTray);
        }

        using var started = Process.Start(start);
    }

    public void Register(string program, Version version, long bytes)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(Listed))
        {
            key.SetValue("DisplayName", AppName);
            key.SetValue("DisplayVersion", version.ToString());
            key.SetValue("DisplayIcon", program);
            key.SetValue("InstallLocation", Path.GetDirectoryName(program)!);
            key.SetValue("UninstallString", $"\"{program}\" {AppStarts.ToRemove}");
            key.SetValue("EstimatedSize", (int)(bytes / 1024), RegistryValueKind.DWord);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        var link = (IShellLink)new ShellLink();
        try
        {
            link.SetPath(program);
            link.SetWorkingDirectory(Path.GetDirectoryName(program)!);
            ((IPersistFile)link).Save(_shortcut, true);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    public void Unregister()
    {
        File.Delete(_shortcut);
        Registry.CurrentUser.DeleteSubKeyTree(Listed, throwOnMissingSubKey: false);
    }

    /// <summary>The script lies outside the folder that it deletes, and waits until this program has ended.</summary>
    public void DeleteLater(string folder, ProgramList files)
    {
        var temp = Path.GetTempPath();
        var script = $"BackSync-{Guid.NewGuid():N}.cmd";
        File.WriteAllText(Path.Combine(temp, script), files.DeleteScript(Place));
        _deletion = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), $@"/d /c .\{script}")
        {
            WorkingDirectory = temp,
            CreateNoWindow = true,
            Environment = { [Place] = folder },
        };
    }

    public void Dispose()
    {
        if (_deletion is not null)
        {
            using var started = Process.Start(_deletion);
            _deletion = null;
        }
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    // IShellLinkW; each method has its place, also those that are not used
    [ComImport]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        void GetPath(nint file, int size, nint found, uint flags);

        void GetIDList(out nint list);

        void SetIDList(nint list);

        void GetDescription(nint text, int size);

        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);

        void GetWorkingDirectory(nint folder, int size);

        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);

        void GetArguments(nint arguments, int size);

        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);

        void GetHotkey(out short key);

        void SetHotkey(short key);

        void GetShowCmd(out int show);

        void SetShowCmd(int show);

        void GetIconLocation(nint file, int size, out int index);

        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int index);

        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string file, uint reserved);

        void Resolve(nint window, uint flags);

        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }

    [ComImport]
    [Guid("0000010B-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPersistFile
    {
        void GetClassID(out Guid id);

        [PreserveSig]
        int IsDirty();

        void Load([MarshalAs(UnmanagedType.LPWStr)] string file, uint mode);

        void Save([MarshalAs(UnmanagedType.LPWStr)] string file, [MarshalAs(UnmanagedType.Bool)] bool remember);

        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string file);

        void GetCurFile(out nint file);
    }
}
