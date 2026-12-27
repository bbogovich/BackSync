using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Windows.Interop;
using BackSync.Core;
using BackSync.Presentation;
using BackSync.Store;
using BackSync.Windows;
using Microsoft.Win32;

namespace BackSync;

public partial class App
{
    private static readonly TimeSpan CopySettingsEvery = TimeSpan.FromSeconds(30);

    private static string Version => typeof(App).Assembly.GetName().Version!.ToString(3);

    /// <summary>Opens what BackSync remembers. Without it nothing is copied, and the window says why (R-DAT-001).</summary>
    private HomeViewModel Remember(Notifier notifier)
    {
        var opening = SqliteStore.Open(_data, TimeProvider.System);
        _store = opening.Store;
        var start = new StartWithWindows(new RunEntry(), Path.Combine(_program, ProgramList.ProgramName), Environment.ProcessPath);
        TaskSetup? setup = null;
        Func<Guid, StoredTask>? open = null;
        Scheduler? scheduler = null;
        List<StoredTask> found = [];
        ConcurrentDictionary<Guid, (StoredTask Stored, TaskCard Card)> tasks = []; // runs are asked for on other threads
        WaitingFiles? waiting = null;
        FileRestorer? restorer = null;
        HistoryLog? history = null;
        SettingsLoader? loader = null;
        if (_store is not null)
        {
            try
            {
                var mover = new FileMover();
                var (letters, probe, partitions, room) =
                    (new DriveLetters(), new NetworkProbe(), new WindowsPartitions(), new WindowsDriveRoom());
                var folders = new NetworkFolders(new PlaceFolders(), letters, probe, TimeProvider.System);
                history = new HistoryLog((IHistoryStore)_store, TimeProvider.System);
                history.Failed += e => _log.Write("Writing the history failed.", e);
                _drives = new DriveRegistry(_store, partitions, folders, mover, TimeProvider.System, history);
                var places = new PlaceRegistry(_store, folders, mover, letters, _drives, TimeProvider.System);
                var scanner = new FolderScanner(new WindowsFolderLister(), () => _store.GetSettings().LeaveOut);
                waiting = new WaitingFiles(_store, places, scanner, TimeProvider.System, history);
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
                restorer = new FileRestorer(
                    _store, places, work, scheduler, mover, new CheckpointStore(), scanner, room, TimeProvider.System, history);
                open = id => new StoredTask(_store, places, work, mover.SetAside, engine, TimeProvider.System, scheduler, id, finder, history: history);
                found.AddRange(_store.GetTasks().Select(t => open(t.Id)));
                var files = new SettingsFiles();
                loader = new SettingsLoader(_store, places, _drives, work, folders, files, TimeProvider.System);
                _copies = new SettingsCopies(_store, _drives, work, files, TimeProvider.System, Environment.MachineName);
                _copies.Failed += e => _log.Write("Copying the settings to a drive failed.", e);
                Watch(places, partitions, probe, removal, history);
                _checks = new DriveChecksViewModel(
                    new DriveChecker(
                        _store, (ICheckStore)_store, places, work, scheduler, mover, new CheckpointStore(), scanner, TimeProvider.System, history),
                    TimeProvider.System, notifier);
                _checks.Failed += e => _log.Write("Checking what is on a drive failed.", e);
                _places = new PlacesViewModel(
                    new PlaceList(_store, _drives, places, room).Read, SignInAndLook, TimeProvider.System, notifier,
                    drive => Unplug(work, drive), _checks);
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
        if (opening.State == StoreState.Unavailable || setup is null || open is null || waiting is null || scheduler is null
            || restorer is null || history is null || loader is null)
        {
            return new HomeViewModel([], notice: notice, notifier: notifier, start: start);
        }

        var copies = Path.Combine(_data, "Opened");
        _ = Task.Run(() => Try("Deleting the copies that were opened", () => WaitingFiles.DeleteCopies(copies)));

        // Asked every hour, because a place may be away when a day is over; it is done once a day (R-CPY-002.C3).
        _cleaning = TimeProvider.System.CreateTimer(_ => DeleteExpired(), null, TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));
        _copying = TimeProvider.System.CreateTimer(_ => CopySettings(), null, CopySettingsEvery, Timeout.InfiniteTimeSpan);
        _tidy = RemoveUnfinished;
        _restoring = new RestoreActionViewModel(restorer);
        _restoring.Failed += e => _log.Write("Putting files back failed.", e);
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
            scheduler: scheduler, pageOf: PageOf, restoreOf: RestoreOf,
            historyOf: () => new HistoryViewModel((IHistoryStore)_store!, _store!.GetTasks, SaveHistory, checks: _checks),
            loadSettings: () => Ask(new LoadSettingsDialog(new LoadSettingsViewModel(loader, ChooseFolder, Loaded))),
            about: () => Ask(new AboutDialog(new AboutViewModel(
                _store!, Version, Environment.OSVersion.VersionString, text => SaveText(text, Texts.ReportFileName, "report")))),
            start: start, openStart: () => Try("Opening the settings of Windows", OpenStartApps));

        TaskCard CardOf(StoredTask stored)
        {
            var task = stored.Task;
            var card = new TaskCard(
                (progress, cancel, ended) => Run(stored, null, progress, cancel, ended), look => Facts(stored, look), stored.OriginalFolder, "",
                reminded: link => Try("Remembering the reminder", () => stored.Reminded(link)),
                makeRoom: (link, files) => Try("Deleting files that were set aside to make room", () => stored.MakeRoom(link, files)),
                agree: stored.Agree, signIn: SignIn, notifier: notifier,
                large: new(stored.Agree, (link, change, cancel) => PutBack(stored, link, change, cancel)), match: stored.Answer,
                setup: new(task.Name, task.Purpose, task.KeepDays, task.Repeat), openVersion: OpenFile, tryAgain: scheduler.TryAgain);
            tasks[task.Id] = (stored, card);
            return card;
        }

        TaskViewModel PageOf(TaskCard card) =>
            new(card, tasks.Values.First(t => t.Card == card).Stored, setup, Removed, drive => Ask(new DriveDialog(drive)), OpenFolder,
                checkpoint => _home!.OpenRestore(checkpoint), ShowPreview);

        // An old version opens as a copy, so that nothing is written in the checkpoint (R-RST-001.C5).
        RestoreViewModel RestoreOf(TaskCheckpoint? chosen) => new(
            [.. tasks.Values.Where(t => t.Stored.Task.Purpose == TaskPurpose.Checkpoint).OrderBy(t => t.Card.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(t => new CheckpointSource(
                    t.Card, t.Stored.OriginalFolder, t.Stored.Checkpoints, t.Stored.PlacesAway,
                    (checkpoint, listed, read, stop) => Compare(t.Stored, checkpoint, listed, read, stop),
                    (checkpoint, path, stop) => OpenCopy(() => t.Stored.CopyOldVersion(checkpoint, path, copies, stop)))
                {
                    Original = new RestoreTarget(t.Stored.OriginalFolder, t.Stored.Task.SourceId),
                    From = checkpoint => t.Stored.Task.Links.FirstOrDefault(l => l.Id == checkpoint.LinkId) is { } link
                        ? new RestoreSource("", checkpoint.Checkpoint, link.DestinationId) : null,
                })],
            _home!.AddCheckpointCommand, chosen, restoring: new(restorer, _restoring!, ChooseFolder, OpenFound));

        string? ChooseFolder(string title)
        {
            var dialog = new OpenFolderDialog { Title = title };
            return dialog.ShowDialog(_window) == true ? dialog.FolderName : null;
        }

        void SaveHistory(string text) => SaveText(text, Texts.HistoryFileName, "history");

        void SaveText(string text, string name, string what)
        {
            var dialog = new SaveFileDialog { FileName = name, DefaultExt = ".txt", Filter = $"{Texts.HistoryFileType}|*.txt" };
            if (dialog.ShowDialog(_window) == true)
            {
                try
                {
                    File.WriteAllText(dialog.FileName, text);
                }
                catch (Exception e)
                {
                    _log.Write($"Saving the {what} failed.", e);
                    throw;
                }
            }
        }

        // A copy as well, checked like a file that is put back; the copies are deleted at the next start.
        bool OpenFound(RestoreSource source, CheckpointFile file, CancellationToken stop) => OpenCopy(() =>
        {
            var folder = Directory.CreateDirectory(Path.Combine(copies, Guid.NewGuid().ToString("N"))).FullName;
            if (restorer.PutBack(source, [file], new RestoreTarget(folder) { IsToOpen = true }, null, stop).Restored is not [var copy])
            {
                return null;
            }

            // beside its folders, because only what is there is deleted later
            var path = Path.Combine(folder, Path.GetFileName(copy.Target));
            if (copy.Target.Split('/', '\\') is [var top, _, ..])
            {
                File.Move(Path.Combine(folder, copy.Target), path);
                Directory.Delete(Path.Combine(folder, top), recursive: true);
            }

            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
            return path;
        });

        CheckpointComparison Compare(
            StoredTask stored, TaskCheckpoint checkpoint, Action<CheckpointComparison>? listed, Action<int, FileSinceCheckpoint>? read,
            CancellationToken stop)
        {
            try
            {
                return stored.Compare(checkpoint, listed, read, stop);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _log.Write("Comparing a checkpoint failed.", e);
                throw;
            }
        }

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
            if (task is { Mode: TaskMode.Automatic } or { Purpose: TaskPurpose.Checkpoint }) // the first one is saved at once (UC-SETUP-03.S4)
            {
                _ = card.UpdateAsync();
            }

            Task.Run(() => Try("Watching the folders of a new task", () => _finder?.Read()));
        }

        // What is stored counts, because loading may have been cut off. The tasks are paused, so none of them runs.
        void Loaded(IReadOnlyList<SyncTask> loaded)
        {
            foreach (var task in _store!.GetTasks())
            {
                if (tasks.TryGetValue(task.Id, out var known))
                {
                    if (loaded.All(l => l.Id != task.Id))
                    {
                        continue;
                    }

                    _home!.Remove(known.Card); // it was loaded before, and has another folder now
                }

                _home!.Add(CardOf(open(task.Id)));
            }

            RefreshPlaces();
            Task.Run(() => Try("Watching the folders of loaded tasks", () => _finder?.Read()));
        }

        // One after the other: a slow drive must not let them pile up.
        void CopySettings()
        {
            Try("Copying the settings to the drives", _copies!.Look);
            Try("Waiting for the next copy", () => _copying?.Change(CopySettingsEvery, Timeout.InfiniteTimeSpan));
        }

        void OpenFile(string folder, string path) => OpenCopy(() => WaitingFiles.CopyTo(copies, folder, path));

        // The files of a checkpoint are read-only, so they are shown where they are (SCR-TASK-01.E6).
        void OpenFolder(string folder) => Try("Opening the folder of a checkpoint", () =>
        {
            if (Directory.Exists(folder)) // never a program of that name
            {
                using var explorer = Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
            }
        });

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

            RemoveUnfinished();
            history.DeleteOld();
            Dispatcher.InvokeAsync(() => _checks!.RemindAsync()); // once for each drive, then not until it was checked (R-HLT-003.C6)
        }

        // What is left of checkpoints that were cut off, once their drive is there (R-CHK-001.C6).
        void RemoveUnfinished()
        {
            foreach (var (stored, _) in tasks.Values)
            {
                Try("Deleting a checkpoint that was cut off", () => stored.RemoveUnfinished(CancellationToken.None));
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

    /// <summary>Notices drives and network places that come and go, once it is started (R-PLC-003).</summary>
    private void Watch(PlaceRegistry places, IPartitions partitions, INetworkProbe probe, DriveRemoval removal, HistoryLog history)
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
        _watcher.DrivesChanged += () => _copying?.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        _watcher.DrivesChanged += () => Dispatcher.BeginInvoke(() =>
        {
            RefreshPlaces();
            _ = AskAboutDrivesAsync(again: false);
        });

        // Told by whoever looked, possibly while a run holds its own data: Home reads on another thread.
        places.Changed += place =>
        {
            Task.Run(() => history.Look(_store!, places, place));
            Task.Run(() => _home?.ReadAgain());
            Task.Run(() => _tidy?.Invoke());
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
}
