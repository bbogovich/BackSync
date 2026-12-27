using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Home: a card for every task, and above them what needs the user (SCR-HOME-01).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class HomeViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly TimeProvider _time;
    private readonly string? _storeNotice;
    private readonly FileQuestionSource? _files;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Lock _reading = new();
    private readonly RelayCommand _update;
    private readonly RelayCommand _openQuestion;
    private readonly RelayCommand _pause;
    private readonly RelayCommand _settings;
    private readonly RelayCommand _back;
    private readonly Scheduler? _scheduler;
    private readonly Func<TaskCard, TaskViewModel>? _pageOf;
    private readonly Func<TaskCheckpoint?, RestoreViewModel>? _restoreOf;
    private readonly StartWithWindows? _start;
    private readonly RelayCommand _restore;
    private readonly RelayCommand _history;
    private readonly RelayCommand[] _add;
    private IReadOnlyList<string> _waitingFiles = [];
    private bool _isUpdating;
    private bool _isPausing;
    private bool _isNotSaved;

    // The cards for other threads: it is never changed, only replaced.
    private volatile TaskCard[] _all = [];

    /// <param name="notice">What is wrong with BackSync's own data, or null.</param>
    /// <param name="files">The questions about files of all tasks; without it there are none.</param>
    /// <param name="addTask">
    /// Opens the setup, for a purpose if one was chosen already. Null when BackSync cannot work: then no task is not
    /// the same as nothing being set up.
    /// </param>
    /// <param name="scheduler">Starts what runs by itself; without it nothing can be paused or set.</param>
    /// <param name="pageOf">Makes the page of a task (SCR-TASK-01).</param>
    /// <param name="restoreOf">Makes the page "Get files back" (SCR-REST-01), beginning with a checkpoint if one was chosen.</param>
    /// <param name="historyOf">Makes the page "History" (SCR-HIST-01).</param>
    /// <param name="loadSettings">Opens "Load settings from a drive" (DLG-SET-01).</param>
    /// <param name="about">Opens "About BackSync" (DLG-SET-02).</param>
    /// <param name="start">Whether BackSync starts with Windows.</param>
    /// <param name="openStart">Opens the page of the settings of Windows with the apps that start.</param>
    public HomeViewModel(
        IEnumerable<TaskCard> cards, TimeProvider? time = null, string? notice = null, Notifier? notifier = null,
        FileQuestionSource? files = null, Action<TaskPurpose?>? addTask = null,
        Scheduler? scheduler = null, Func<TaskCard, TaskViewModel>? pageOf = null,
        Func<TaskCheckpoint?, RestoreViewModel>? restoreOf = null, Func<HistoryViewModel>? historyOf = null,
        Action? loadSettings = null, Action? about = null, StartWithWindows? start = null, Action? openStart = null)
    {
        _time = time ?? TimeProvider.System;
        (_storeNotice, _files, _scheduler, _pageOf, _restoreOf, _start) = (notice, files, scheduler, pageOf, restoreOf, start);
        Notifier = notifier ?? new Notifier(_time);
        _update = new RelayCommand(() => _ = UpdateAllAsync(), () => !_isUpdating && Cards.Any(c => c.CanRun && !c.Setup.IsCheckpoint));
        _openQuestion = new RelayCommand(
            OpenMostSerious, () => LargeCard is { } large ? large.CanRun : _waitingFiles.Count > 0);
        _add = [.. new TaskPurpose?[] { null, TaskPurpose.Same, TaskPurpose.Backup, TaskPurpose.Checkpoint }.Select(purpose =>
            new RelayCommand(() => addTask?.Invoke(purpose), () => CanAdd))];
        CanAdd = addTask is not null;
        _pause = new RelayCommand(() => _ = PauseOrContinueAsync(), () => _scheduler is not null && !_isPausing);
        _settings = new RelayCommand(() => Page = new SettingsViewModel(_scheduler!, loadSettings, about, start, openStart), () => _scheduler is not null);
        _restore = new RelayCommand(() => OpenRestore(), () => _restoreOf is not null);
        _history = new RelayCommand(() => Page = historyOf!(), () => historyOf is not null);
        _back = new RelayCommand(() => Page = null, () => true);
        IsPaused = _scheduler?.IsPaused == true;
        _scheduler?.PausedLong += OnPausedLong;
        _waitingFiles = TryReadFiles();
        foreach (var card in cards)
        {
            Take(card);
        }

        Show();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>A question about a large change is to be shown (DLG-SAFE-02).</summary>
    public event EventHandler<LargeChangeViewModel>? QuestionOpened;

    /// <summary>How two folders are to be matched is to be asked (DLG-SETUP-04).</summary>
    public event EventHandler<MatchViewModel>? MatchOpened;

    /// <summary>The questions about files are to be shown (DLG-SAFE-01).</summary>
    public event EventHandler<FileQuestionsViewModel>? FilesOpened;

    public ObservableCollection<TaskCard> Cards { get; } = [];

    public bool CanAdd { get; }

    /// <summary>Nothing has been set up yet (S1). It is not said when BackSync cannot read what was set up.</summary>
    public bool IsEmpty => CanAdd && Cards.Count == 0;

    public string Title => IsEmpty ? Texts.EmptyTitle
        : Overall == LinkStatus.UpToDate && Notice is null ? Texts.HomeTitleAllWell : Texts.HomeTitle;

    /// <summary>The most serious status of all tasks that are not paused, for the title and the icon beside the clock.</summary>
    public LinkStatus Overall { get; private set; }

    /// <summary>The most serious status of all tasks in words.</summary>
    public string StatusText { get; private set; } = "";

    /// <summary>What the attention bar says (E1), the most serious first; otherwise null.</summary>
    public string? Notice { get; private set; }

    /// <summary>What the button in the attention bar does, or null when there is nothing to answer.</summary>
    public string? QuestionText { get; private set; }

    public ICommand OpenQuestionCommand => _openQuestion;

    /// <summary>Runs all tasks, one after the other.</summary>
    public ICommand UpdateCommand => _update;

    /// <summary>Whether everything is paused (S5). A single task that is paused shows that on its card.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>What the bar says while everything is paused, otherwise null.</summary>
    public string? PausedText => IsPaused ? Texts.PausedAll : null;

    /// <summary>"Pause everything", or "Continue" while it is paused (E6).</summary>
    public string PauseText => IsPaused ? Texts.PauseContinue : Texts.PauseAll;

    public ICommand PauseCommand => _pause;

    /// <summary>What is shown in place of Home: a <see cref="TaskViewModel"/>, a <see cref="SettingsViewModel"/>, a <see cref="RestoreViewModel"/>,
    /// a <see cref="HistoryViewModel"/>, or null.</summary>
    public object? Page
    {
        get;
        private set
        {
            (field as IDisposable)?.Dispose();
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Page)));
        }
    }

    public ICommand SettingsCommand => _settings;

    /// <summary>"Get files back" (SCR-REST-01.I1).</summary>
    public ICommand RestoreCommand => _restore;

    /// <summary>The way to "History" (I1).</summary>
    public ICommand HistoryCommand => _history;

    /// <summary>Returns to Home.</summary>
    public ICommand BackCommand => _back;

    public ICommand AddTaskCommand => _add[0];

    public ICommand AddSameCommand => _add[1];

    public ICommand AddBackupCommand => _add[2];

    public ICommand AddCheckpointCommand => _add[3];

    public Notifier Notifier { get; }

    /// <summary>BackSync cannot work, so its window opens also when Windows starts it.</summary>
    public bool MustBeSeen => _storeNotice is not null;

    private TaskCard? LargeCard => Cards.FirstOrDefault(c => c.HasLarge);

    /// <summary>What the user must know about how BackSync's data was found (R-DAT-001.C3, C8).</summary>
    public static string? NoticeFor(StoreOpening opening) => opening.State switch
    {
        StoreState.StartedAgain => Texts.NoticeStartedAgain.With(opening.DamagedCopy ?? opening.Path),
        StoreState.TooNew => Texts.NoticeTooNew.With(opening.Path),
        StoreState.Unavailable => Texts.NoticeUnavailable.With(opening.Path),
        _ => null,
    };

    /// <summary>Shows a task that was just set up, and looks after it from now on.</summary>
    public void Add(TaskCard card)
    {
        Take(card);
        Show();
        card.Start();
        if (Page is RestoreViewModel && card.Setup.IsCheckpoint)
        {
            OpenRestore(); // its folder can be chosen there now
        }
    }

    /// <summary>Shows "Get files back", with this checkpoint chosen if there is one.</summary>
    public void OpenRestore(TaskCheckpoint? chosen = null) => Page = _restoreOf?.Invoke(chosen);

    /// <summary>Shows the page of the task (SCR-TASK-01.I1).</summary>
    public void Open(TaskCard card) => Page = _pageOf?.Invoke(card);

    /// <summary>Shows a task no longer, because it is being removed. Its run has to have ended.</summary>
    public void Remove(TaskCard card)
    {
        Cards.Remove(card);
        _all = [.. Cards];
        card.Stop(); // it may still be waiting for its turn in "Update everything"
        card.Dispose();
        if (Page is TaskViewModel page && page.Card == card)
        {
            Page = null;
        }

        Show();
        _ = Task.Run(ReadFiles); // its questions are gone
    }

    /// <summary>Pauses everything, or ends that pause (E6).</summary>
    public async Task PauseOrContinueAsync()
    {
        if (_scheduler is not { } scheduler || _isPausing)
        {
            return;
        }

        var isPaused = !IsPaused;
        _isPausing = true;
        Show();
        try
        {
            await Task.Run(isPaused ? scheduler.Pause : scheduler.Continue);
            (IsPaused, _isNotSaved) = (isPaused, false);
            await Task.Run(ReadAgain);
        }
        catch (Exception)
        {
            _isNotSaved = true;
        }
        finally
        {
            _isPausing = false;
            Show();
        }
    }

    /// <summary>Works the status of each task out now and every hour (R-HLT-001.C5, C6).</summary>
    public void Start() => ForAll(c => c.Start());

    /// <summary>Works the status out now, for example after the computer has slept. It returns at once.</summary>
    public void Refresh() => ForAll(c => c.Refresh());

    /// <summary>Shows what was noticed meanwhile, without looking for the folders. Not for the thread of the user interface.</summary>
    public void ReadAgain() => ForAll(c => c.ReadAgain());

    /// <summary>
    /// Brings all tasks up to date: what is kept the same comes first, so that the backups hold its result. No checkpoint is
    /// saved: each would take as much room as the whole folder.
    /// </summary>
    public async Task UpdateAllAsync()
    {
        if (_isUpdating)
        {
            return;
        }

        _isUpdating = true;
        var hold = _scheduler?.Hold();
        try
        {
            foreach (var card in Cards.Where(c => !c.Setup.IsCheckpoint).OrderBy(c => c.Setup.Purpose).ToList())
            {
                await card.UpdateNextAsync();
            }
        }
        finally
        {
            _isUpdating = false;
            Show();
            await Task.Run(() => hold?.Dispose());
        }
    }

    /// <summary>
    /// Shows what this destination waits for, a large change or how its folders are matched, or the first large change of all.
    /// </summary>
    /// <returns>Whether there was a question that can be answered now.</returns>
    public bool OpenQuestion(Guid? link = null) =>
        Cards.Any(c => c.OpenQuestion(link)) || (link is not null && Cards.Any(c => c.OpenMatch(link)));

    /// <summary>Shows the questions about files, beginning with this one if it is still open (R-UI-002.C4).</summary>
    /// <returns>Whether there were any.</returns>
    public async Task<bool> OpenFilesAsync(SyncQuestion? first = null)
    {
        if (_files is not { } files)
        {
            return false;
        }

        var source = files with { Look = Look };
        var waiting = await Task.Run(Look);
        if (waiting.Count == 0)
        {
            return false;
        }

        FilesOpened?.Invoke(this, new FileQuestionsViewModel(source, waiting, first, _time, OnSettled));
        return true;

        IReadOnlyList<WaitingFile> Look()
        {
            var found = files.Look();
            if (found.Count != Volatile.Read(ref _waitingFiles).Count)
            {
                ReadAgain(); // some were answered or withdrawn
            }

            return found;
        }
    }

    /// <summary>Looks whether BackSync still starts with Windows, because the user can change that there.</summary>
    public void LookAtStart()
    {
        (Page as SettingsViewModel)?.LookAtStart();
        var before = StartNotice;
        _start?.Refresh();
        if (StartNotice != before)
        {
            Show();
        }
    }

    /// <summary>Stops all runs, allows no other, and waits until unfinished copies are discarded.</summary>
    /// <returns>Whether all have ended within the time.</returns>
    public bool StopAndWait(TimeSpan limit)
    {
        ForAll(c => c.Stop()); // all at once, so that none begins while another ends
        var end = Environment.TickCount64 + (long)limit.TotalMilliseconds;
        return Cards.Aggregate(true, (all, card) =>
            card.StopAndWait(TimeSpan.FromMilliseconds(Math.Max(0, end - Environment.TickCount64))) && all);
    }

    public void Dispose()
    {
        _scheduler?.PausedLong -= OnPausedLong;
        ForAll(c => c.Dispose());
    }

    private void ForAll(Action<TaskCard> action)
    {
        foreach (var card in _all)
        {
            action(card);
        }
    }

    private void OnPausedLong() => Post(() => Notifier.Tell(Notification.ForPaused()));

    private void Take(TaskCard card)
    {
        card.PropertyChanged += (_, _) => Show();
        card.Published += ReadFiles;
        card.QuestionOpened += (_, question) => QuestionOpened?.Invoke(this, question);
        card.MatchOpened += (_, question) => MatchOpened?.Invoke(this, question);
        Cards.Add(card);
        _all = [.. Cards];
    }

    /// <summary>The answer is carried out by the task that the file belongs to.</summary>
    private void OnSettled(OpenQuestion question)
    {
        Notifier.Forget((question.LinkId, question.Asked.Path));
        Cards.FirstOrDefault(c => c.Backups.Any(b => b.Id == question.LinkId))?.RunSoon();
    }

    private void OpenMostSerious()
    {
        if (LargeCard is { } card)
        {
            card.OpenQuestion();
        }
        else
        {
            _ = OpenFilesAsync();
        }
    }

    /// <summary>Whoever reads last also shows last. It is not for the thread of the user interface.</summary>
    private void ReadFiles()
    {
        lock (_reading)
        {
            var files = TryReadFiles();
            Post(() =>
            {
                Volatile.Write(ref _waitingFiles, files);
                Show();
            });
        }
    }

    private IReadOnlyList<string> TryReadFiles()
    {
        try
        {
            return _files?.Paths() ?? [];
        }
        catch (Exception)
        {
            return _waitingFiles; // the tasks show that BackSync's data cannot be read
        }
    }

    private void Post(Action action) => _context.Do(action);

    private void Show()
    {
        // Paused is not serious, and hides nothing that is.
        var first = Cards.MinBy(c => (c.Overall == LinkStatus.Paused, c.Overall));
        Overall = first?.Overall ?? (CanAdd ? LinkStatus.NoBackupYet : LinkStatus.Problem);
        StatusText = Cards.MinBy(c => c.Status)?.StatusText ?? (CanAdd ? Texts.EmptyTitle : Texts.StatusProblem);

        string?[] notices = [_storeNotice, _isNotSaved ? Texts.NotSavedProblem.Text : null, StartNotice, .. Cards.SelectMany(c => c.LargeNotices), FilesNotice, .. Cards.SelectMany(c => c.LateNotices)];
        Notice = notices.Any(n => n is not null) ? string.Join("\n\n", notices.Where(n => n is not null)) : null;
        QuestionText = LargeCard is not null ? Texts.LargeOpen : _waitingFiles.Count > 0 ? Texts.FilesOpen : null;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        foreach (var command in _add.Append(_update).Append(_openQuestion).Append(_pause).Append(_settings).Append(_restore).Append(_history))
        {
            command.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Only an entry that leads nowhere: switched off is what the user wants.</summary>
    private string? StartNotice => _start is { State: StartState.Lost }
        ? (_start.CanChange ? Texts.NoticeStartLost : Texts.NoticeProgramMoved).With(_start.Target!)
        : null;

    private string? FilesNotice => _waitingFiles switch
    {
        [] => null,
        [var one] => Texts.Format(Texts.FilesWaitingOne, FileQuestionsViewModel.NameOf(one)),
        var many => Texts.Format(Texts.FilesWaitingMany, many.Count),
    };
}
