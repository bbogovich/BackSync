using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Interop;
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
    private LogFile? _log;
    private DriveRegistry? _drives;
    private ITimer? _cleaning;
    private HomeViewModel? _home;
    private MainWindow? _window;
    private TrayIcon? _icon;
    private StopDialog? _stopDialog;
    private DeviceNotices? _notices;
    private HwndSource? _messages;
    private PlaceWatcher? _watcher;
    private PlacesViewModel? _places;
    private PlacesWindow? _placesWindow;
    private nint _windowHandle;

    // The questions about drives that were shown since the start. Each is shown by itself only once.
    private readonly HashSet<string> _shown = [];
    private bool _isAsking;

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
        _window = new MainWindow(_home, _places is null ? null : OpenPlaces);
        _windowHandle = new WindowInteropHelper(_window).EnsureHandle();
        _icon = new TrayIcon(_home, _places, _window.BringToFront, OpenPlaces, AskToStop);
        _instance.Listen(() => Dispatcher.BeginInvoke(_window.BringToFront));
        _window.BringToFront();

        // Last, so that the icon is there to tell that the backup is late. Timers stand still while the computer sleeps.
        _home.Start();
        _watcher?.Start();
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
        _watcher?.Dispose();
        _messages?.Dispose();
        _notices?.Dispose();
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
        var log = _log = new LogFile(data, TimeProvider.System);
        var opening = SqliteStore.Open(data, TimeProvider.System);
        _store = opening.Store;
        StoredBackup? stored = null;
        if (_store is not null)
        {
            try
            {
                var mover = new FileMover();
                var (letters, probe, partitions, room) =
                    (new DriveLetters(), new NetworkProbe(), new WindowsPartitions(), new WindowsDriveRoom());
                var folders = new NetworkFolders(new PlaceFolders(), letters, probe, TimeProvider.System);
                _drives = new DriveRegistry(_store, partitions, folders, mover, TimeProvider.System);
                var places = new PlaceRegistry(_store, folders, mover, letters, _drives, TimeProvider.System);
                var removal = new DriveRemoval();
                var work = new DriveWork(_drives, removal, TimeProvider.System);
                stored = new StoredBackup(
                    _store, places, work, mover, mover.SetAside,
                    new SyncEngine(new FolderScanner(new WindowsFolderLister()), mover, room),
                    TimeProvider.System, Texts.TaskName, original, backup);
                Watch(places, partitions, probe, removal);
                _places = new PlacesViewModel(
                    new PlaceList(_store, _drives, places, room).Read, SignInAndLook, TimeProvider.System, drive => Unplug(work, drive));
                _places.Refused += (_, _) => OpenPlaces(); // the card says why; that is no notification (UXR-GEN-004.C1)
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
            Run, Facts, stored.OriginalFolder, backup, notice: notice,
            reminded: link => Try("Remembering the reminder", () => stored.Reminded(link)),
            makeRoom: (link, files) => Try("Deleting files that were set aside to make room", () => stored.MakeRoom(link, files)),
            agree: stored.Agree, signIn: SignIn);

        void DeleteExpired() => Try("Deleting old files that were set aside", stored.DeleteExpired);

        void Try(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                log.Write($"{what} failed. {e}");
            }
        }

        IReadOnlyList<DestinationFacts> Facts(bool look)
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
            finally
            {
                if (look)
                {
                    Dispatcher.BeginInvoke(() => _ = AskAboutDrivesAsync(again: false));
                }
            }
        }

        IReadOnlyList<DestinationRun> Run(
            IProgress<RunProgress> progress, CancellationToken cancel, Action<DestinationRun> ended)
        {
            try
            {
                return stored.Run(progress, cancel, run =>
                {
                    if (run.Error is { } error)
                    {
                        log.Write($"The backup to {run.Folder} failed. {error}");
                    }

                    ended(run);
                });
            }
            catch (Exception e)
            {
                log.Write($"The backup failed. {e}");
                throw;
            }
            finally
            {
                Dispatcher.BeginInvoke(() => _ = AskAboutDrivesAsync(again: true));
            }
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            _watcher?.LookNow();
            _home?.Refresh();
        }
    }

    /// <summary>Notices drives and network places that come and go, once it is started (R-PLC-003).</summary>
    private void Watch(PlaceRegistry places, IPartitions partitions, INetworkProbe probe, DriveRemoval removal)
    {
        var notices = _notices = new DeviceNotices();

        // Windows tells about partitions only to windows at the top level. This one is never shown.
        _messages = new HwndSource(new HwndSourceParameters("BackSync") { Width = 0, Height = 0, WindowStyle = 0 });
        _messages.AddHook(OnMessage);
        removal.Window = _messages.Handle;
        removal.Reported += text => _log?.Write(text);
        removal.Cancelled += _ => _watcher?.LookNow();
        _watcher = new PlaceWatcher(_store!, places, _drives!, partitions, notices, probe, TimeProvider.System);
        _watcher.Failed += e => _log?.Write($"Looking for drives and places failed. {e}");
        _watcher.DrivesChanged += () => Dispatcher.BeginInvoke(() =>
        {
            RefreshPlaces();
            _ = AskAboutDrivesAsync(again: false);
        });

        // Told by whoever looked, possibly while a run holds its own data: Home reads on another thread.
        places.Changed += _ =>
        {
            Task.Run(() => _home?.ReadAgain());
            Dispatcher.BeginInvoke(RefreshPlaces);
        };

        nint OnMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
        {
            notices.Take(message, wParam, lParam);
            var answer = removal.Take(message, wParam, lParam);
            handled |= answer is not null;
            return answer ?? 0;
        }
    }

    private void OpenPlaces()
    {
        if (_placesWindow is null)
        {
            _placesWindow = new PlacesWindow(_places!);
            if (_window is { IsVisible: true } && _window.WindowState != WindowState.Minimized)
            {
                _placesWindow.Owner = _window; // otherwise it would be hidden with it
            }

            _placesWindow.Closed += (_, _) => _placesWindow = null;
            _placesWindow.Show();
            RefreshPlaces();
        }

        _placesWindow.Activate();
    }

    /// <summary>Also while the window is closed, because the menu of the icon lists the connected drives.</summary>
    private void RefreshPlaces() => _ = _places?.RefreshAsync();

    /// <summary>Has a drive let go (R-PLC-004). It is called on another thread.</summary>
    private UnplugResult Unplug(DriveWork work, Guid drive)
    {
        try
        {
            return work.Unplug(drive);
        }
        catch (Exception e)
        {
            _log?.Write($"Letting go of a drive failed. {e}");
            throw;
        }
        finally
        {
            _watcher?.LookNow();
        }
    }

    private void SignIn(string folder)
    {
        if (NetworkSignIn.Ask(folder, _windowHandle) is { } error)
        {
            _log?.Write($"The sign-in to a NAS ended with error {error}.");
        }
    }

    private void SignInAndLook(string folder)
    {
        SignIn(folder);
        _watcher?.LookNow();
    }

    /// <summary>
    /// Asks what only the user can tell about the drives that are connected (DLG-PLACE-01, R-PLC-002.C4 to C6). With
    /// again it also asks what was left unanswered before.
    /// </summary>
    private async Task AskAboutDrivesAsync(bool again)
    {
        if (_isAsking || _drives is not { } drives)
        {
            return;
        }

        _isAsking = true;
        try
        {
            var cancelled = new HashSet<string>();
            string? retry = null;
            var hasFailed = false;
            while (true)
            {
                var open = await Task.Run(drives.Questions);
                if (open.FirstOrDefault(q => q.Key == retry || (!cancelled.Contains(q.Key) && (again || !_shown.Contains(q.Key))))
                    is not { } question)
                {
                    return;
                }

                _shown.Add(question.Key);
                var asked = new DriveDialogViewModel(question)
                {
                    Problem = hasFailed && question.Key == retry ? Texts.DriveProblem : null,
                };
                if (!Ask(new DriveDialog(asked)))
                {
                    cancelled.Add(question.Key);
                    retry = null;
                    continue;
                }

                // Two alike are only looked for again.
                retry = question.Key;
                hasFailed = question.Kind == DriveQuestionKind.Unsure
                    && !await Task.Run(() => drives.Answer(question, asked.Answer, asked.Name, asked.OffSite));
                _watcher?.LookNow();
            }
        }
        catch (Exception e)
        {
            _log?.Write($"Asking about a drive failed. {e}");
        }
        finally
        {
            _isAsking = false;
        }
    }

    /// <summary>Shows the dialog over the window, or alone when the window is hidden.</summary>
    private bool Ask(Window dialog)
    {
        if (_window is { IsVisible: true } && _window.WindowState != WindowState.Minimized)
        {
            dialog.Owner = _window;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        return dialog.ShowDialog() == true;
    }

    private void AskToStop()
    {
        if (_stopDialog is not null)
        {
            _stopDialog.Activate(); // the menu can be opened while the question is
            return;
        }

        _stopDialog = new StopDialog();
        var stop = Ask(_stopDialog);
        _stopDialog = null;
        if (stop)
        {
            _home?.StopAndWait(StopLimit);
            Shutdown();
        }
    }
}
