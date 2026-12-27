using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using BackSync.Core;
using BackSync.Presentation;
using BackSync.Store;
using BackSync.Windows;
using Microsoft.Win32;
using Windows.UI.ViewManagement;

namespace BackSync;

/// <summary>Puts the parts together. The app lives with its icon, not with its window (R-RUN-001.C2, C3).</summary>
[SuppressMessage("Design", "CA1001", Justification = "OnExit disposes what must be; the rest ends with the process.")]
public partial class App : Application
{
    // Windows gives an app about 5 seconds when the session ends.
    private static readonly TimeSpan SessionEndLimit = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan StopLimit = TimeSpan.FromSeconds(10);

    private readonly string _data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BackSync");
    private readonly LogFile _log;
    private Notifier? _notifier;
    private UISettings? _settings;
    private bool _isTellingError;
    private SingleInstance? _instance;
    private IStore? _store;
    private DriveRegistry? _drives;
    private ITimer? _cleaning;
    private ITimer? _copying;
    private SettingsCopies? _copies;
    private ChangeFinder? _finder;
    private Scheduler? _scheduler;
    private WindowsPower? _power;
    private Action? _startRuns;
    private Action? _tidy;
    private int _isFinding;
    private HomeViewModel? _home;
    private MainWindow? _window;
    private TrayIcon? _icon;
    private StopDialog? _stopDialog;
    private SetupDialog? _setupDialog;
    private LargeChangeDialog? _changeDialog;
    private MatchDialog? _matchDialog;
    private FileQuestionsDialog? _filesDialog;
    private DeviceNotices? _notices;
    private HwndSource? _messages;
    private PlaceWatcher? _watcher;
    private RestoreActionViewModel? _restoring;
    private PlacesViewModel? _places;
    private DriveChecksViewModel? _checks;
    private PlacesWindow? _placesWindow;
    private nint _windowHandle;

    // The questions about drives that were shown since the start. Each is shown by itself only once.
    private readonly HashSet<string> _shown = [];
    private bool _isAsking;
    private Window? _question;

    public App() => _log = new LogFile(_data, TimeProvider.System);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CatchErrors();
        var startedFor = AppStarts.Of(e.Args);
        if (startedFor is AppStart.Install or AppStart.Remove)
        {
            ChangeProgram(startedFor == AppStart.Remove);
            return;
        }

        _instance = SingleInstance.TryStart(InstanceName, callsFirst: startedFor != AppStart.Tray);
        if (_instance is null)
        {
            Shutdown();
            return;
        }

        FollowTextSize();
        var notifier = _notifier = new Notifier(TimeProvider.System); // here, where it finds the thread of the windows

        _home = Remember(notifier);
        _window = new MainWindow(_home, _places is null ? null : OpenPlaces);
        _windowHandle = new WindowInteropHelper(_window).EnsureHandle();
        _icon = new TrayIcon(_home, _places, _window.BringToFront, AskToStop);
        notifier.Opened += (_, e) => Open(e);
        _home.QuestionOpened += (_, e) => AskAboutChange(e);
        _home.MatchOpened += (_, e) => AskAboutMatch(e);
        _home.FilesOpened += (_, e) => AskAboutFiles(e);
        _instance.Listen(() => Dispatcher.BeginInvoke(_window.BringToFront), () => Dispatcher.BeginInvoke(StopNow));
        if (startedFor != AppStart.Tray || _home.MustBeSeen)
        {
            _window.BringToFront();
        }

        _window.Activated += (_, _) => _home.LookAtStart(); // the user may come from the settings of Windows

        // What was only told while the window was closed is asked when it opens.
        _window.IsVisibleChanged += (_, _) => AskWhenOpen();
        _window.StateChanged += (_, _) => AskWhenOpen();

        // Last, so that the icon is there to tell that the backup is late. Timers stand still while the computer sleeps.
        _home.Start();
        _startRuns?.Invoke();
        _watcher?.Start();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
#if DEBUG
        if (e.Args.Contains("--fail"))
        {
            Dispatcher.BeginInvoke((Action)(() => throw new InvalidOperationException("Asked for with --fail."))); // R-UI-002.TC-M1
        }
#endif
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _scheduler?.Hold(); // nothing begins by itself while the runs are stopped
        _checks?.StopAndWait(TimeSpan.Zero); // it has nothing to lose but the file that it reads
        _restoring?.StopAndWait(SessionEndLimit / 2);
        _home?.StopAndWait(SessionEndLimit / 2);
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged; // it would keep the app in memory
        _restoring?.StopAndWait(StopLimit); // before what it needs is gone
        _restoring?.Dispose();
        _checks?.StopAndWait(StopLimit);
        _scheduler?.Dispose(); // first, so that no run begins any more
        _finder?.Dispose();
        _watcher?.Dispose();
        _messages?.Dispose();
        _notices?.Dispose();
        _home?.Dispose();
        _power?.Dispose();
        _notifier?.Dispose();
        _icon?.Dispose();
        _cleaning?.Dispose();
        _copying?.Dispose();
        _store?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }

    private bool IsWindowOpen => _window is { IsVisible: true } && _window.WindowState != WindowState.Minimized;

    /// <summary>Notes what nobody expected and says what to do, instead of ending without a word (R-UI-002.C6).</summary>
    private void CatchErrors()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            e.Handled = true;
            var hasToStop = _icon is null; // it has not come to its start
            _log.Write("An unexpected error in the window.", e.Exception);
            Dispatcher.BeginInvoke(() => TellError(e.Exception, hasToStop));
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            _log.Write("An unexpected error in the background.", e.Exception);
            Dispatcher.BeginInvoke(() => TellError(e.Exception, hasToStop: false));
        };

        // On any other thread .NET ends the app afterwards.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            var error = e.ExceptionObject as Exception ?? new InvalidOperationException();
            _log.Write("An unexpected error ends BackSync.", error);
            Dispatcher.Invoke(() => TellError(error, hasToStop: true));
        };
    }

    /// <summary>One at a time: an error that repeats itself is only noted meanwhile.</summary>
    private void TellError(Exception error, bool hasToStop)
    {
        if (_isTellingError && !hasToStop)
        {
            return;
        }

        _isTellingError = true;
        var shown = new ErrorViewModel(error, hasToStop, _log.Location);
        try
        {
            Ask(new ErrorDialog(shown));
        }
        catch (Exception e)
        {
            _log.Write("Showing an error failed.", e);
            MessageBox.Show(shown.Message, Texts.AppName);
        }

        _isTellingError = false;
        if (hasToStop)
        {
            Shutdown(1);
        }
    }

    /// <summary>WPF does not follow the text size of Windows by itself (UXR-GEN-002.C3).</summary>
    private void FollowTextSize()
    {
        string[] sizes = ["TextSize", "DialogTitleSize", "TitleSize"];
        var normal = sizes.ToDictionary(s => s, s => (double)Resources[s]);
        try
        {
            _settings = new UISettings();
            _settings.TextScaleFactorChanged += (_, _) => Dispatcher.BeginInvoke(Apply); // told on another thread
            Apply();
        }
        catch (Exception e)
        {
            _log.Write("Reading the text size of Windows failed.", e);
        }

        void Apply()
        {
            foreach (var (size, value) in normal)
            {
                Resources[size] = value * _settings!.TextScaleFactor;
            }
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            _watcher?.LookNow();
            _finder?.AfterSleep();
            _scheduler?.Look();
            _home?.Refresh();
        }
        else if (e.Mode == PowerModes.StatusChange)
        {
            _power?.Take();
        }
    }
}
