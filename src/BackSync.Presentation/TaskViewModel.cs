using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>One folder of a task, as its page shows it.</summary>
/// <param name="Updated">When it was last brought up to date, in words.</param>
public sealed record TaskSide(string Folder, string State, string Updated, string RemindAfter)
{
    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement =>
        $"{Folder}, {State}, {Texts.TaskUpdatedColumn}: {Updated}, {Texts.TaskRemindColumn}: {RemindAfter}";
}

/// <summary>The page of a task: how it stands, what was not copied, and everything that can be changed (SCR-TASK-01).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed partial class TaskViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly StoredTask _stored;
    private readonly TaskSetup _setup;
    private readonly Action<TaskCard> _removed;
    private readonly Func<DriveDialogViewModel, bool> _askDrive;
    private readonly RelayCommand _run;
    private readonly RelayCommand _showFirst;
    private readonly RelayCommand _pause;
    private readonly RelayCommand _change;
    private readonly RelayCommand _rename;
    private readonly RelayCommand _addDrive;
    private readonly RelayCommand _remove;
    private readonly RelayCommand _removeYes;
    private readonly RelayCommand _removeNo;
    private readonly Action<PreviewViewModel>? _preview;
    private IReadOnlyList<TaskSide> _sides = [];
    private IReadOnlyList<SkippedFile> _skipped = [];
    private SyncTask _task;
    private bool _isBusy;

    /// <param name="removed">Told when the task is gone, so that its card goes too.</param>
    /// <param name="askDrive">Lets the user name a drive (DLG-PLACE-01); false when they did not.</param>
    /// <param name="openFolder">Opens a folder in File Explorer.</param>
    /// <param name="restore">Shows "Get files back" with a checkpoint chosen (SCR-REST-01.I1).</param>
    /// <param name="preview">Shows what a run would do (DLG-TASK-01).</param>
    public TaskViewModel(
        TaskCard card, StoredTask stored, TaskSetup setup, Action<TaskCard> removed, Func<DriveDialogViewModel, bool>? askDrive = null,
        Action<string>? openFolder = null, Action<TaskCheckpoint>? restore = null, Action<PreviewViewModel>? preview = null)
    {
        (_openFolder, _restore, _preview) = (openFolder, restore, preview);
        (Card, _stored, _setup, _removed, _askDrive) = (card, stored, setup, removed, askDrive ?? (_ => false));
        _task = stored.Task;
        _run = new RelayCommand(RunOrStop, () => (IsRunning ? Card.StopCommand : Card.UpdateCommand).CanExecute(null));
        _showFirst = new RelayCommand(() => _preview?.Invoke(new PreviewViewModel(Card, _stored.Preview)), () => HasPreview);
        _pause = new RelayCommand(() => _ = PauseOrContinueAsync(), () => !_isBusy);
        _change = new RelayCommand(() => OpenChange(isRename: false), () => !_isBusy);
        _rename = new RelayCommand(() => OpenChange(isRename: true), () => !_isBusy);
        _addDrive = new RelayCommand(OpenAdding, () => !_isBusy && CanAddDrive);
        _remove = new RelayCommand(() => AskToRemove(true), () => !_isBusy);
        _removeYes = new RelayCommand(() => _ = RemoveAsync(), () => !_isBusy && IsAskingToRemove);
        _removeNo = new RelayCommand(() => AskToRemove(false), () => !_isBusy && IsAskingToRemove);
        _deleteYes = new RelayCommand(() => _ = DeleteCheckpointAsync(), () => !_isBusy && _toDelete is not null);
        _deleteNo = new RelayCommand(() => AskToDelete(null), () => !_isBusy && _toDelete is not null);
        Card.PropertyChanged += OnCardChanged;
        Card.StopCommand.CanExecuteChanged += OnRunChanged;
        Card.UpdateCommand.CanExecuteChanged += OnRunChanged;
        _shownPlaces = Card.PlacesSeen;
        Reading = ReadCheckpointsAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The same status, messages and answers as on Home.</summary>
    public TaskCard Card { get; }

    public string Name => Card.Name;

    /// <summary>What it does, and when (E1).</summary>
    public string About => Texts.Format(
        Texts.TaskAbout, Card.Purpose, TaskTimes.NameOf(_task));

    public string StatusText => Card.StatusText;

    public LinkStatus Status => Card.Status;

    public bool IsRunning => Card.IsRunning;

    public int ProgressPercent => Card.ProgressPercent;

    /// <summary>The file that is being copied (S1), or null.</summary>
    public string? CurrentFile => Card.CurrentFile is { } file ? Texts.Format(Texts.TaskCopyingFile, file) : null;

    /// <summary>"Update now", or "Stop" while it runs (E3).</summary>
    public string RunText => IsRunning ? Texts.TaskStop : Card.UpdateText;

    public ICommand RunCommand => _run;

    /// <summary>Whether there is "Show me first" (E4): a checkpoint copies everything that is new, and changes nothing.</summary>
    public bool HasPreview => _preview is not null && !Card.Setup.IsCheckpoint;

    public ICommand PreviewCommand => _showFirst;

    public bool IsPaused => _task.Paused;

    public string PauseText => IsPaused ? Texts.PauseContinue : Texts.TaskPause;

    public ICommand PauseCommand => _pause;

    /// <summary>The first folder; it has no time of its own.</summary>
    public TaskSide Original => new(Card.OriginalFolder, StateOf(Card.OriginalFolder), "", "");

    /// <summary>What the first column of the table is called: no folder of two that are kept the same is the backup.</summary>
    public string SideColumn => Card.Setup.Pick(Texts.TaskFolderColumn, Texts.TaskOtherFolderColumn, Texts.TaskCheckpointFolderColumn);

    /// <summary>The destinations (E2).</summary>
    public IReadOnlyList<TaskSide> Sides => _sides = Kept(_sides,
    [
        .. Card.Backups.Select(line => new TaskSide(
            line.Folder, StateOf(line.Folder), UpdatedOf(line.Facts?.LastSuccessUtc),
            line.Facts is not { } facts ? "" : facts.RemindDays is { } days ? Texts.Format(Texts.SetupDays, days) : Texts.TaskNever)),
    ]);

    /// <summary>What the last run did not copy (E5), once for all destinations when the reason is the same.</summary>
    public IReadOnlyList<SkippedFile> Skipped => _skipped = Kept(_skipped,
        [.. Card.Backups.SelectMany(line => line.Skipped.Select(s => new SkippedFile(s, line.IsTriedAgain, Card.Setup))).Distinct()]);

    public bool HasSkipped => Skipped.Count > 0;

    /// <summary>The names are not stored: after a restart only that there were some is known. Otherwise null.</summary>
    public string? SkippedBefore =>
        !HasSkipped && Card.Backups.Any(b => b.Facts?.LastRun?.Outcome == RunOutcome.CompleteWithSkips) 
            ? Card.Setup.IsCheckpoint ? Texts.TaskCheckpointSkippedBefore : Texts.TaskSkippedBefore : null;

    /// <summary>The form that changes the task (E7), or null while it is closed.</summary>
    public TaskChangeViewModel? Change { get; private set; }

    /// <summary>The form that adds a drive (E7), or null while it is closed.</summary>
    public TaskDriveViewModel? Adding { get; private set; }

    public ICommand ChangeCommand => _change;

    public ICommand RenameCommand => _rename;

    /// <summary>Two folders that are kept the same are two (F-BAK-2).</summary>
    public bool CanAddDrive => !Card.Setup.IsSame;

    public ICommand AddDriveCommand => _addDrive;

    public ICommand RemoveCommand => _remove;

    /// <summary>S3: it is asked before a task is removed.</summary>
    public bool IsAskingToRemove { get; private set; }

    public string RemoveQuestion => Texts.Format(
        Card.Setup.IsCheckpoint ? Texts.TaskCheckpointsRemoveQuestion : Texts.TaskRemoveQuestion, Name);

    public ICommand RemoveYesCommand => _removeYes;

    public ICommand KeepCommand => _removeNo;

    /// <summary>What went wrong with the last thing that was asked for, or null.</summary>
    public string? Problem { get; private set; }

    public void Dispose()
    {
        Card.PropertyChanged -= OnCardChanged;
        Card.StopCommand.CanExecuteChanged -= OnRunChanged;
        Card.UpdateCommand.CanExecuteChanged -= OnRunChanged;
        Adding?.Dispose();
        _isClosed = true;
    }

    /// <summary>Pauses this task alone, or ends that; a pause of everything is another matter (A-RUN-1.P1).</summary>
    public Task PauseOrContinueAsync()
    {
        var isPaused = !IsPaused;
        return DoAsync(() => ChangeAsync(task => task with { Paused = isPaused }));
    }

    /// <summary>Removes the task. No file of the user is touched, on either side.</summary>
    public Task RemoveAsync() => DoAsync(async () =>
    {
        await Card.HoldAsync();
        try
        {
            await Task.Run(() => _stored.Remove(CancellationToken.None));
        }
        catch
        {
            Card.Release();
            throw;
        }

        _removed(Card);
    });

    /// <summary>The list that is shown stays while it says the same; each step of a run would build the table again.</summary>
    private static IReadOnlyList<T> Kept<T>(IReadOnlyList<T> shown, IReadOnlyList<T> now) => shown.SequenceEqual(now) ? shown : now;

    private async Task DoAsync(Func<Task> action)
    {
        if (_isBusy)
        {
            return;
        }

        (_isBusy, Problem) = (true, null);
        Show();
        try
        {
            await action();
        }
        catch (Exception)
        {
            Problem = Texts.NotSavedProblem.Text;
        }
        finally
        {
            _isBusy = false;
            Show();
        }
    }

    private async Task ChangeAsync(Func<SyncTask, SyncTask> change)
    {
        await Task.Run(() => _stored.Change(change));
        await ShowTaskAsync();
    }

    private async Task ShowTaskAsync()
    {
        _task = await Task.Run(() => _stored.Task);
        Card.Take(_task);
        await Task.Run(Card.ReadAgain);
    }

    private void OpenChange(bool isRename)
    {
        CloseForms();
        Change = new TaskChangeViewModel(
            _task, Card.Backups.ToDictionary(b => b.Id, b => b.Folder), isRename,
            async change =>
            {
                await ChangeAsync(change);
                CloseForms();
            },
            CloseForms);
        Show();
    }

    private void OpenAdding()
    {
        CloseForms();
        Adding = new TaskDriveViewModel(
            _setup, _stored, _askDrive,
            async () =>
            {
                await ShowTaskAsync();
                CloseForms();
            },
            CloseForms);
        Show();
    }

    private void CloseForms()
    {
        Adding?.Dispose();
        (Change, Adding, IsAskingToRemove, _toDelete, Problem) = (null, null, false, null, null);
        Show();
    }

    private void AskToRemove(bool isAsking)
    {
        CloseForms();
        IsAskingToRemove = isAsking;
        Show();
    }

    private void RunOrStop() => (IsRunning ? Card.StopCommand : Card.UpdateCommand).Execute(null);

    private string StateOf(string folder)
    {
        var away = Card.Backups.SelectMany(b => b.Facts?.Away ?? []).FirstOrDefault(a => a.Folder == folder);
        return away switch
        {
            null => Texts.PlaceConnected,
            { State: PlaceState.Released } => Texts.PlaceReleased,
            _ => PlaceCardViewModel.AwayText(away.SinceUtc, Card.Time),
        };
    }

    private string UpdatedOf(DateTime? utc)
    {
        if (utc is not { } success)
        {
            return Texts.TaskNever;
        }

        var local = Card.Local(success);
        return Texts.Format(local.Date == Card.Local(Card.Now).Date ? Texts.TaskToday : Texts.TaskOn, local);
    }

    private void OnCardChanged(object? sender, PropertyChangedEventArgs e)
    {
        Show();
        ReadCheckpointsWhenChanged();
    }

    private void OnRunChanged(object? sender, EventArgs e) => _run.RaiseCanExecuteChanged();

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        foreach (var command in new[] { _run, _showFirst, _pause, _change, _rename, _addDrive, _remove, _removeYes, _removeNo, _deleteYes, _deleteNo })
        {
            command.RaiseCanExecuteChanged();
        }
    }
}
