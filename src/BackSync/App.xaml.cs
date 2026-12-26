using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using BackSync.Core;
using BackSync.Presentation;
using BackSync.Store;
using BackSync.Windows;
using Microsoft.Win32;

namespace BackSync;

/// <summary>Puts the parts together. The app lives with its icon, not with its window (R-RUN-001.C2, C3).</summary>
[SuppressMessage("Design", "CA1001", Justification = "OnExit disposes what must be; the rest ends with the process.")]
public partial class App : Application
{
    // Windows gives an app about 5 seconds when the session ends.
    private static readonly TimeSpan SessionEndLimit = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan StopLimit = TimeSpan.FromSeconds(10);

    private SingleInstance? _instance;
    private IStore? _store;
    private ITimer? _cleaning;
    private HomeViewModel? _home;
    private MainWindow? _window;
    private TrayIcon? _icon;
    private StopDialog? _stopDialog;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _instance = SingleInstance.TryStart("BackSync");
        if (_instance is null)
        {
            Shutdown();
            return;
        }

        // Two fixed folders until tasks can be set up. They are BackSync's own, so no other file can be replaced.
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "BackSync");
        var original = Path.Combine(folder, "Original");
        var backup = Path.Combine(folder, "Backup");
        _home = Remember(original, backup);
        _window = new MainWindow(_home);
        _icon = new TrayIcon(_home, _window.BringToFront, AskToStop);
        _instance.Listen(() => Dispatcher.BeginInvoke(_window.BringToFront));
        _window.BringToFront();

        // Last, so that the icon is there to tell that the backup is late. Timers stand still while the computer sleeps.
        _home.Start();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _home?.StopAndWait(SessionEndLimit);
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged; // it would keep the app in memory
        _home?.Dispose();
        _icon?.Dispose();
        _cleaning?.Dispose();
        _store?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Opens what BackSync remembers. Without it nothing is copied, and the window says why (R-DAT-001).</summary>
    private HomeViewModel Remember(string original, string backup)
    {
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BackSync");
        var log = new LogFile(data, TimeProvider.System);
        var opening = SqliteStore.Open(data, TimeProvider.System);
        _store = opening.Store;
        StoredBackup? stored = null;
        if (_store is not null)
        {
            try
            {
                var mover = new FileMover();
                var places = new PlaceRegistry(_store, new PlaceFolders(), mover, new DriveLetters(), TimeProvider.System);
                stored = new StoredBackup(
                    _store, places, mover, mover.SetAside,
                    new SyncEngine(new FolderScanner(new WindowsFolderLister()), mover, new WindowsDriveRoom()),
                    TimeProvider.System, Texts.TaskName, original, backup);
            }
            catch (Exception e)
            {
                opening = opening with { State = StoreState.Unavailable, Error = e };
            }
        }

        if (opening.State != StoreState.Ready)
        {
            log.Write($"Opening {opening.Path}: {opening.State}. {opening.Error}");
        }

        var notice = HomeViewModel.NoticeFor(opening);
        if (stored is null)
        {
            return new HomeViewModel(null, null, original, backup, notice: notice);
        }

        // Asked every hour, because the backup may be away when a day is over; it is done once a day (R-CPY-002.C3).
        _cleaning = TimeProvider.System.CreateTimer(_ => DeleteExpired(), null, TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));
        return new HomeViewModel(
            Run, Facts, stored.OriginalFolder, stored.BackupFolder, notice: notice, reminded: Reminded, makeRoom: stored.MakeRoom, agree: stored.Agree);

        void DeleteExpired()
        {
            try
            {
                stored.DeleteExpired();
            }
            catch (Exception e)
            {
                log.Write($"Deleting old files that were set aside failed. {e}");
            }
        }

        LinkFacts Facts(bool look)
        {
            try
            {
                return stored.Facts(look);
            }
            catch (Exception e)
            {
                log.Write($"Working out the status failed. {e}");
                throw;
            }
        }

        void Reminded()
        {
            try
            {
                stored.Reminded();
            }
            catch (Exception e)
            {
                log.Write($"Remembering the reminder failed. {e}");
            }
        }

        RunResult Run(IProgress<RunProgress> progress, CancellationToken cancel)
        {
            try
            {
                return stored.Run(progress, cancel);
            }
            catch (Exception e)
            {
                log.Write($"The backup failed. {e}");
                throw;
            }
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            _home?.Refresh();
        }
    }

    private void AskToStop()
    {
        if (_stopDialog is not null)
        {
            _stopDialog.Activate(); // the menu can be opened while the question is
            return;
        }

        _stopDialog = new StopDialog();
        if (_window is { IsVisible: true } && _window.WindowState != WindowState.Minimized)
        {
            _stopDialog.Owner = _window;
            _stopDialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        var stop = _stopDialog.ShowDialog() == true;
        _stopDialog = null;
        if (stop)
        {
            _home?.StopAndWait(StopLimit);
            Shutdown();
        }
    }
}
