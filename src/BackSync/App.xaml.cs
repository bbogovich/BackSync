using System.Collections.Concurrent;
using System.Diagnostics;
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
    private ChangeFinder? _finder;
    private Scheduler? _scheduler;
    private WindowsPower? _power;
    private Action? _startRuns;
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
    private PlacesViewModel? _places;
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
        _instance = SingleInstance.TryStart("BackSync");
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
        _instance.Listen(() => Dispatcher.BeginInvoke(_window.BringToFront));
        _window.BringToFront();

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
        _home?.StopAndWait(SessionEndLimit);
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged; // it would keep the app in memory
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

    /// <summary>Opens what a notification was about, also when the window was closed (R-UI-002.C4).</summary>
    private void Open(Notification notification)
    {
        if (notification.About is DriveQuestion)
        {
            _question?.Activate();
            _ = AskAboutDrivesAsync(again: true);
        }
        else if (notification.Kind == NotificationKind.CanBeUnplugged)
        {
            OpenPlaces();
        }
        else
        {
            _window!.BringToFront(); // the message of the backup is there, with its answer
            if (notification.About is SyncQuestion file)
            {
                _ = _home!.OpenFilesAsync(file);
            }
            else if (notification is { Kind: NotificationKind.Question, About: Guid link })
            {
                _home!.OpenQuestion(link);
            }
            else
            {
                _home!.BackCommand.Execute(null); // it is about Home, not about the page that was left open
            }
        }
    }

    private void AskWhenOpen()
    {
        if (IsWindowOpen)
        {
            _ = AskAboutDrivesAsync(again: false);
        }
    }

    /// <summary>Opens what BackSync remembers. Without it nothing is copied, and the window says why (R-DAT-001).</summary>
    private HomeViewModel Remember(Notifier notifier)
    {
        var opening = SqliteStore.Open(_data, TimeProvider.System);
        _store = opening.Store;
        TaskSetup? setup = null;
        Func<Guid, StoredTask>? open = null;
        Scheduler? scheduler = null;
        List<StoredTask> found = [];
        ConcurrentDictionary<Guid, (StoredTask Stored, TaskCard Card)> tasks = []; // runs are asked for on other threads
        WaitingFiles? waiting = null;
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
                var scanner = new FolderScanner(new WindowsFolderLister());
                waiting = new WaitingFiles(_store, places, scanner, TimeProvider.System);
                var removal = new DriveRemoval();
                var work = new DriveWork(_drives, removal, TimeProvider.System);
                var engine = new SyncEngine(scanner, mover, room, TimeProvider.System);
                setup = new TaskSetup(_store, places, _drives, work, mover, engine, TimeProvider.System);

                var changes = new FolderNotices();
                changes.Lost += e => _log.Write("Notices about changes in a folder were lost.", e);
                var finder = _finder = new ChangeFinder(_store, places, work, scanner, changes, TimeProvider.System);
                finder.Failed += e => _log.Write("Looking for changes failed.", e);
                engine.Scanned += finder.Scanned;

                var power = _power = new WindowsPower(Texts.AwakeReason);
                power.Reported += text => _log.Write(text);
                scheduler = _scheduler = new Scheduler(_store, places, work, power, TimeProvider.System, finder);
                scheduler.Failed += e => _log.Write("Starting a run failed.", e);
                open = id => new StoredTask(_store, places, work, mover.SetAside, engine, TimeProvider.System, scheduler, id, finder);
                found.AddRange(_store.GetTasks().Select(t => open(t.Id)));
                Watch(places, partitions, probe, removal);
                _places = new PlacesViewModel(
                    new PlaceList(_store, _drives, places, room).Read, SignInAndLook, TimeProvider.System, notifier,
                    drive => Unplug(work, drive));
                _places.Refused += (_, _) => OpenPlaces(); // the card says why; that is no notification (UXR-GEN-004.C1)
            }
            catch (Exception e)
            {
                opening = opening with { State = StoreState.Unavailable, Error = e };
            }
        }

        if (opening.State != StoreState.Ready)
        {
            _log.Write($"Opening the data: {opening.State}.", opening.Error);
        }

        var notice = HomeViewModel.NoticeFor(opening);
        if (opening.State == StoreState.Unavailable || setup is null || open is null || waiting is null || scheduler is null)
        {
            return new HomeViewModel([], notice: notice, notifier: notifier);
        }

        var copies = Path.Combine(_data, "Opened");
        _ = Task.Run(() => Try("Deleting the copies that were opened", () => WaitingFiles.DeleteCopies(copies)));

        // Asked every hour, because a place may be away when a day is over; it is done once a day (R-CPY-002.C3).
        _cleaning = TimeProvider.System.CreateTimer(_ => DeleteExpired(), null, TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));
        List<TaskCard> cards = [.. found.Select(CardOf)];

        // A turn comes on any thread; the card belongs to the thread of the windows.
        _startRuns = () => scheduler.Start(turn => Dispatcher.InvokeAsync(() =>
            tasks.TryGetValue(turn.TaskId, out var task)
                ? task.Card.RunDueAsync(
                    turn.LinkId, turn.HasArrived, turn.IsRetry,
                    (progress, cancel, ended) => Run(task.Stored, turn, progress, cancel, ended))
                : Task.FromResult(true)).Task.Unwrap());
        return new HomeViewModel(
            cards, notice: notice, notifier: notifier, addTask: SetUp,
            files: new(
                () => [.. _store!.GetQuestions().Where(q => q.Answer is null).Select(q => q.Asked.Path)],
                waiting.Look, waiting.Answer, (question, side) => OpenCopy(() => waiting.CopyTo(copies, question, side))),
            scheduler: scheduler, pageOf: PageOf);

        TaskCard CardOf(StoredTask stored)
        {
            var task = stored.Task;
            var card = new TaskCard(
                (progress, cancel, ended) => Run(stored, null, progress, cancel, ended), look => Facts(stored, look), stored.OriginalFolder, "",
                reminded: link => Try("Remembering the reminder", () => stored.Reminded(link)),
                makeRoom: (link, files) => Try("Deleting files that were set aside to make room", () => stored.MakeRoom(link, files)),
                agree: stored.Agree, signIn: SignIn, notifier: notifier,
                large: new(stored.Agree, (link, change, cancel) => PutBack(stored, link, change, cancel)), match: stored.Answer,
                setup: new(task.Name, task.Purpose, task.KeepDays), openVersion: OpenFile, tryAgain: scheduler.TryAgain);
            tasks[task.Id] = (stored, card);
            return card;
        }

        TaskViewModel PageOf(TaskCard card) =>
            new(card, tasks.Values.First(t => t.Card == card).Stored, setup, Removed, drive => Ask(new DriveDialog(drive)));

        void Removed(TaskCard card)
        {
            foreach (var id in tasks.Where(t => t.Value.Card == card).Select(t => t.Key))
            {
                tasks.TryRemove(id, out _);
            }

            _home!.Remove(card);
            RefreshPlaces();
        }

        // The setup asks for what it needs; its task then has a card like all others (FL-SETUP-01).
        void SetUp(TaskPurpose? purpose)
        {
            if (_setupDialog is not null)
            {
                _setupDialog.Activate();
                return;
            }

            _setupDialog = new SetupDialog(new SetupViewModel(
                setup, Started, purpose, drive => Ask(new DriveDialog(drive)), OpenFile));
            Ask(_setupDialog);
            _setupDialog = null;
        }

        void Started(SyncTask task, MatchAnswer? answer)
        {
            var stored = open(task.Id);
            if (answer is not null)
            {
                stored.Answer(task.Links[0].Id, answer);
            }

            var card = CardOf(stored);
            _home!.Add(card);
            RefreshPlaces();
            if (task.Mode == TaskMode.Automatic)
            {
                _ = card.UpdateAsync();
            }

            Task.Run(() => Try("Watching the folders of a new task", () => _finder?.Read()));
        }

        void OpenFile(string folder, string path) => OpenCopy(() => WaitingFiles.CopyTo(copies, folder, path));

        // A copy, so that the version itself cannot be changed (DLG-SAFE-01.I2).
        bool OpenCopy(Func<string?> make)
        {
            try
            {
                if (make() is not { } copy)
                {
                    return false;
                }

                using var program = Process.Start(new ProcessStartInfo(copy) { UseShellExecute = true });
                return true;
            }
            catch (Exception e)
            {
                _log.Write("Opening a version of a file failed.", e);
                return false;
            }
        }

        RunResult PutBack(StoredTask stored, Guid link, LargeChange change, CancellationToken cancel)
        {
            try
            {
                var result = stored.PutBack(link, change, cancel);
                foreach (var left in result.Skipped)
                {
                    _log.Write($"Not put back: {left.Reason}, {left.Path}");
                }

                return result;
            }
            catch (Exception e)
            {
                _log.Write("Putting files back failed.", e);
                throw;
            }
        }

        void DeleteExpired()
        {
            foreach (var (stored, _) in tasks.Values)
            {
                Try("Deleting old files that were set aside", stored.DeleteExpired);
            }
        }

        void Try(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                _log.Write($"{what} failed.", e);
            }
        }

        IReadOnlyList<DestinationFacts> Facts(StoredTask stored, bool look)
        {
            try
            {
                return stored.Facts(look);
            }
            catch (Exception e)
            {
                _log.Write("Working out the status failed.", e);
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
            StoredTask stored, Turn? turn, IProgress<RunProgress> progress, CancellationToken cancel, Action<DestinationRun> ended)
        {
            try
            {
                return stored.Run(progress, cancel, run =>
                {
                    if (run.Error is { } error)
                    {
                        _log.Write("The run to one folder failed.", error);
                    }

                    ended(run);
                }, turn);
            }
            catch (Exception e)
            {
                _log.Write("The run of a task failed.", e);
                throw;
            }
            finally
            {
                // What was left unanswered is asked again only when the user has just asked for a run (UXR-GEN-004.C2).
                Dispatcher.BeginInvoke(() => _ = AskAboutDrivesAsync(again: turn is null));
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

    /// <summary>Notices drives and network places that come and go, once it is started (R-PLC-003).</summary>
    private void Watch(PlaceRegistry places, IPartitions partitions, INetworkProbe probe, DriveRemoval removal)
    {
        var notices = _notices = new DeviceNotices();

        // Windows tells about partitions only to windows at the top level. This one is never shown.
        _messages = new HwndSource(new HwndSourceParameters("BackSync") { Width = 0, Height = 0, WindowStyle = 0 });
        _messages.AddHook(OnMessage);
        removal.Window = _messages.Handle;
        removal.Reported += (text, e) => _log.Write(text, e);
        removal.Cancelled += _ => _watcher?.LookNow();
        _watcher = new PlaceWatcher(_store!, places, _drives!, partitions, notices, probe, TimeProvider.System);
        _watcher.Failed += e =>
        {
            _log.Write("Looking for drives and places failed.", e);
            Find();
        };
        _watcher.DrivesChanged += Find;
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

        // Changes are looked for once the drives were, so that no task runs before it is known which of them are there.
        void Find()
        {
            if (Interlocked.Exchange(ref _isFinding, 1) == 0)
            {
                _finder?.Start();
            }
        }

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
            if (IsWindowOpen)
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
            _log.Write("Letting go of a drive failed.", e);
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
            _log.Write($"The sign-in to a NAS ended with error {error}.");
        }
    }

    private void SignInAndLook(string folder)
    {
        SignIn(folder);
        _watcher?.LookNow();
    }

    /// <summary>
    /// Asks what only the user can tell about the drives that are connected (DLG-PLACE-01, R-PLC-002.C4 to C6). With
    /// again it also asks what was left unanswered before. Without it nothing opens while the window is closed: the user is
    /// told beside the clock, and a click asks (R-UI-002.C4).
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
                if (!again && !IsWindowOpen)
                {
                    var untold = open.Where(q => !_shown.Contains(q.Key)).ToList();
                    if (Notification.ForDrives(untold) is { } told)
                    {
                        _notifier?.Tell(told, [.. untold.Select(q => q.Key)]);
                    }

                    return;
                }

                if (open.FirstOrDefault(q => q.Key == retry || (!cancelled.Contains(q.Key) && (again || !_shown.Contains(q.Key))))
                    is not { } question)
                {
                    return;
                }

                _shown.Add(question.Key);
                var asked = new DriveDialogViewModel(question)
                {
                    Problem = hasFailed && question.Key == retry ? Texts.DriveProblem.With(question.Drive.Name) : null,
                };
                _question = new DriveDialog(asked);
                var isAnswered = Ask(_question);
                _question = null;
                if (!isAnswered)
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
            _log.Write("Asking about a drive failed.", e);
        }
        finally
        {
            _isAsking = false;
        }
    }

    /// <summary>Shows the dialog over the window, or alone when the window is hidden.</summary>
    private bool Ask(Window dialog)
    {
        if (IsWindowOpen)
        {
            dialog.Owner = _setupDialog is { IsVisible: true } ? _setupDialog : _window;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        return dialog.ShowDialog() == true;
    }

    /// <summary>Asks about a large change. Whatever closes the dialog, only its two answers change anything (R-SAF-002.C4).</summary>
    private void AskAboutChange(LargeChangeViewModel change)
    {
        if (_changeDialog is not null)
        {
            _changeDialog.Activate(); // a notification can be clicked while the question is open
            return;
        }

        _changeDialog = new LargeChangeDialog(change);
        var isAnswered = Ask(_changeDialog);
        var putsBack = _changeDialog.PutsBack;
        _changeDialog = null;
        if (isAnswered)
        {
            _ = putsBack ? change.PutBackAsync() : change.ProceedAsync();
        }
    }

    /// <summary>Asks how two filled folders are to be matched. Closing it decides nothing (DLG-SETUP-04).</summary>
    private void AskAboutMatch(MatchViewModel match)
    {
        if (_matchDialog is not null)
        {
            _matchDialog.Activate();
            return;
        }

        _matchDialog = new MatchDialog(match);
        var isAnswered = Ask(_matchDialog);
        _matchDialog = null;
        if (isAnswered)
        {
            _ = match.ConfirmAsync();
        }
    }

    /// <summary>Asks about files with two versions. The answers are taken while the dialog is open (DLG-SAFE-01).</summary>
    private void AskAboutFiles(FileQuestionsViewModel files)
    {
        if (_filesDialog is not null)
        {
            _filesDialog.Activate();
            return;
        }

        _filesDialog = new FileQuestionsDialog(files);
        Ask(_filesDialog);
        _filesDialog = null;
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
            _scheduler?.Hold();
            _home?.StopAndWait(StopLimit);
            Shutdown();
        }
    }
}
