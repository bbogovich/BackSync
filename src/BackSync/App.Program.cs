using System.Diagnostics;
using System.IO;
using BackSync.Core;
using BackSync.Presentation;
using BackSync.Store;
using BackSync.Windows;

namespace BackSync;

/// <content>Installing, updating and removing (R-RUN-004): the same program, started with another word.</content>
public partial class App
{
    private const string InstanceName = "BackSync";

    // Beside the data and not above it, because an update replaces this whole folder.
    private readonly string _program = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "BackSync");

    private static void OpenStartApps()
    {
        using var settings = Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });
    }

    /// <summary>Shows only the dialog. It opens no data, so that the running BackSync goes on until it is asked to end.</summary>
    private void ChangeProgram(bool isRemoval)
    {
        _instance = SingleInstance.TryStart(InstanceName + ".Install");
        if (_instance is null)
        {
            Shutdown();
            return;
        }

        FollowTextSize();
        var entry = new RunEntry();
        var isDataKept = true;
        using var host = new ProgramHost(InstanceName);
        var installer = new Installer(host, entry, AppContext.BaseDirectory, _program, DeleteData);
        var model = new ProgramViewModel(
            installer, isRemoval, Version, _program, _data, () => new StartWithWindows(entry, installer.Program, installer.Program).State);
        model.Failed += e =>
        {
            if (isDataKept) // else the log would put the folder there again
            {
                _log.Write(isRemoval ? "Removing BackSync failed." : "Installing BackSync failed.", e);
            }
        };
        var dialog = new ProgramDialog(model);
        _instance.Listen(() => Dispatcher.BeginInvoke(() => dialog.Activate()));
        dialog.ShowDialog();
        Shutdown();

        void DeleteData()
        {
            StoreData.Delete(_data);
            isDataKept = false;
        }
    }
}
