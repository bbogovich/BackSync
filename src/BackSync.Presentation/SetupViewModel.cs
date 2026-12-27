using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The dialogs of the setup, in their order (FL-SETUP-01).</summary>
public enum SetupStep
{
    Purpose,
    Folders,

    /// <summary>Only when both folders of a task that keeps them the same contain files.</summary>
    Match,
    Times,
    Summary,
}

/// <summary>Sets up a task in four steps (DLG-SETUP-01 to DLG-SETUP-05). Nothing is written before the start.</summary>
/// <remarks>Make and use it on the thread of the user interface; it looks at folders on others.</remarks>
public sealed class SetupViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly (string Text, string Yes, string No)[] Questions =
    [
        (Texts.SetupHelpBoth, Texts.SetupHelpBothYes, Texts.SetupHelpBothNo),
        (Texts.SetupHelpDate, Texts.SetupHelpDateYes, Texts.SetupHelpDateNo),
        (Texts.SetupHelpFollow, Texts.SetupHelpFollowYes, Texts.SetupHelpFollowNo),
    ];

    private static readonly TaskPurpose[] Offered = [TaskPurpose.Same, TaskPurpose.Backup];
    private static readonly int[] KeptDays = [7, 30, 90, 0];
    private readonly TaskSetup _setup;
    private readonly Action<SyncTask, MatchAnswer?> _started;
    private readonly Func<DriveDialogViewModel, bool> _askDrive;
    private readonly Action<string, string>? _openVersion;
    private readonly CancellationTokenSource _closed = new();
    private readonly List<(Partition Partition, NewDrive Drive)> _named = [];

    // The drives that the user did not want to name.
    private readonly HashSet<Partition> _refused = [];
    private readonly RelayCommand _next;
    private readonly RelayCommand _back;
    private readonly RelayCommand _addDrive;
    private readonly RelayCommand _checkAgain;
    private readonly RelayCommand _stop;
    private readonly RelayCommand _answerYes;
    private readonly RelayCommand _answerNo;
    private CancellationTokenSource? _look;
    private CancellationTokenSource? _compare;
    private string? _name;
    private int _question = -1;
    private bool _isStarting;

    /// <param name="started">Told of the task that was made, and how its folders are to be matched if that was asked.</param>
    /// <param name="purpose">When it was chosen already, the setup begins with the folders.</param>
    /// <param name="askDrive">Lets the user name a drive (DLG-PLACE-01); false when they did not.</param>
    /// <param name="openVersion">Opens a file, given its folder and path.</param>
    public SetupViewModel(
        TaskSetup setup, Action<SyncTask, MatchAnswer?> started, TaskPurpose? purpose = null, Func<DriveDialogViewModel, bool>? askDrive = null,
        Action<string, string>? openVersion = null)
    {
        (_setup, _started, _askDrive, _openVersion) = (setup, started, askDrive ?? (_ => false), openVersion);
        _next = new RelayCommand(() => _ = NextAsync(), () => CanGoOn);
        _back = new RelayCommand(GoBack, () => Step > SetupStep.Purpose && !IsBusy);
        _addDrive = new RelayCommand(AddDrive, () => !IsSame && !IsBusy);
        _checkAgain = new RelayCommand(() => _ = CheckAgainAsync(), () => !IsBusy);
        _stop = new RelayCommand(() => _compare?.Cancel(), () => IsComparing);
        _answerYes = new RelayCommand(() => Answer(true), () => Question is not null);
        _answerNo = new RelayCommand(() => Answer(false), () => Question is not null);
        Purposes = new(OnPurpose, Offered.Select(p =>
            (p, TaskTexts.PurposeOf(p), (string?)(p == TaskPurpose.Same ? Texts.PurposeSameAbout : Texts.PurposeBackupAbout))));
        Modes = new(
            Show,
            (TaskMode.Automatic, Texts.SetupAutomatic, $"{Texts.SetupAutomaticAbout} {Texts.SetupNotAutomaticYet}"),
            (TaskMode.OnRequest, Texts.SetupOnRequest, Texts.SetupOnRequestAbout));
        Modes.Choose(TaskMode.Automatic);
        KeepDays = new(Show, KeptDays.Select(d =>
            (d, TaskTexts.Kept(d, Texts.SetupDays, Texts.SetupKeepNot), (string?)null)));
        KeepDays.Choose(TaskSetup.KeepDays);
        First = NewFolder(Texts.SetupFromBackup);
        Destinations.Add(NewFolder(Texts.SetupToBackup));
        OffersRead = ReadOffersAsync();
        if (purpose is { } chosen)
        {
            Purposes.Choose(chosen);
            Step = SetupStep.Folders;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public SetupStep Step { get; private set; }

    public string StepText
    {
        get
        {
            var number = Step switch { SetupStep.Purpose => 1, SetupStep.Folders => 2, SetupStep.Summary => 4, _ => 3 };
            return Step == SetupStep.Purpose
                ? Texts.Format(Texts.SetupStep, number)
                : Texts.Format(Texts.SetupStepOf, number, TaskTexts.PurposeOf(Purpose));
        }
    }

    public string Title => Step switch
    {
        SetupStep.Purpose => Texts.SetupTitlePurpose,
        SetupStep.Folders => Texts.SetupTitleFolders,
        SetupStep.Match => Texts.MatchTitle,
        SetupStep.Times => Texts.SetupTitleTimes,
        _ => Texts.SetupTitleSummary,
    };

    public string NextText => Step == SetupStep.Summary ? Texts.SetupStart : Texts.SetupNext;

    public ICommand NextCommand => _next;

    public ICommand BackCommand => _back;

    /// <summary>The task was made, and the dialog can close.</summary>
    public bool IsDone { get; private set; }

    /// <summary>Why the task could not be made although no folder is to blame, or null.</summary>
    public string? Error { get; private set; }

    /// <summary>What to do; none is chosen for the user. A checkpoint is offered once BackSync can save one.</summary>
    public Choices<TaskPurpose> Purposes { get; }

    public ICommand HelpCommand => new RelayCommand(() => Ask(0), () => true);

    /// <summary>The question that is asked now, or null.</summary>
    public string? Question => _question < 0 ? null : Questions[_question].Text;

    public string? AnswerYesText => _question < 0 ? null : Questions[_question].Yes;

    public string? AnswerNoText => _question < 0 ? null : Questions[_question].No;

    public ICommand AnswerYesCommand => _answerYes;

    public ICommand AnswerNoCommand => _answerNo;

    /// <summary>What to do when the answers lead to a purpose that cannot be chosen yet.</summary>
    public string? HelpResult { get; private set; }

    public SetupFolder First { get; private set; }

    public ObservableCollection<SetupFolder> Destinations { get; } = [];

    /// <summary>The network computers and drives that can be chosen by name.</summary>
    public IReadOnlyList<PlaceOffer> Offers { get; private set; } = [];

    public ICommand AddDriveCommand => _addDrive;

    /// <summary>Whether there can be more than one destination.</summary>
    public bool CanAddDrives => !IsSame;

    /// <summary>The name of the folder, until the user gives another.</summary>
    public string Name
    {
        get => _name ?? (First.Path.Length == 0 ? "" : First.LeafName);
        set
        {
            _name = value;
            Show();
        }
    }

    public ICommand CheckAgainCommand => _checkAgain;

    public bool HasErrors => All.Any(f => f.Error is not null || f.Warning is not null);

    /// <summary>What BackSync is doing now, or null.</summary>
    public string? BusyText { get; private set; }

    public bool IsComparing => _compare is not null;

    /// <summary>The folders may not change while they are compared or marked.</summary>
    public bool IsIdle => !IsBusy;

    public ICommand StopCommand => _stop;

    /// <summary>How two filled folders are to be matched, or null when that is not a question.</summary>
    public MatchViewModel? Match { get; private set; }

    public Choices<TaskMode> Modes { get; }

    public Choices<int> KeepDays { get; }

    public string? KeepWarning => KeepDays.Chosen!.Value == 0 ? Texts.SetupKeepWarning : null;

    public string WillDo { get; private set; } = "";

    public string Deleted { get; private set; } = "";

    public string Never { get; private set; } = "";

    public string FirstRun { get; private set; } = "";

    /// <summary>Ends when all that is known about the chosen folders is shown.</summary>
    public Task Looking { get; private set; } = Task.CompletedTask;

    public Task OffersRead { get; }

    private bool IsSame => Purposes.Chosen?.Value == TaskPurpose.Same;

    private TaskPurpose Purpose => Purposes.Chosen?.Value ?? TaskPurpose.Backup;

    private bool IsBusy => IsComparing || _isStarting || IsDone;

    private IEnumerable<SetupFolder> All => [First, .. Destinations];

    private bool CanGoOn => !IsBusy && Step switch
    {
        SetupStep.Purpose => Purposes.Chosen is not null,
        SetupStep.Folders => All.All(f => f.IsReady) && !string.IsNullOrWhiteSpace(Name),
        SetupStep.Match => Match!.CanConfirm,
        _ => true,
    };

    private TaskDraft Draft => new(Name.Trim(), Purpose, First.Chosen, [.. Destinations.Select(d => d.Chosen)])
    {
        Mode = Modes.Chosen!.Value,
        KeepDays = KeepDays.Chosen!.Value,
    };

    public async Task NextAsync()
    {
        if (!CanGoOn)
        {
            return;
        }

        switch (Step)
        {
            case SetupStep.Folders when IsSame:
                await CompareAsync();
                break;
            case SetupStep.Folders:
                Go(SetupStep.Times);
                break;
            case SetupStep.Times:
                Summarize();
                Go(SetupStep.Summary);
                break;
            case SetupStep.Summary:
                await StartAsync();
                break;
            default:
                Go(Step + 1);
                break;
        }
    }

    /// <summary>Looks at the folders again, after the user has made room or connected a drive.</summary>
    public Task CheckAgainAsync() => Looking = LookAsync();

    public async Task NameDriveAsync(SetupFolder folder)
    {
        if (folder.Unnamed is { } partition && AskDrive(partition))
        {
            await CheckAgainAsync();
        }
    }

    /// <summary>Stops looking and comparing. A start that is going on comes to its end, and is told as always.</summary>
    public void Dispose() => _closed.Cancel();

    private void OnPurpose()
    {
        (_question, HelpResult) = (-1, null);
        if (First is null)
        {
            return;
        }

        // The labels depend on the purpose; the folders that were chosen stay.
        var chosen = All.Select(f => f.Chosen).Take(IsSame ? 2 : int.MaxValue).ToList();
        First = NewFolder(IsSame ? Texts.FirstFolderLabel : Texts.SetupFromBackup).With(chosen[0]);
        Destinations.Clear();
        foreach (var folder in chosen.Skip(1))
        {
            Destinations.Add(NewFolder(IsSame ? Texts.SecondFolderLabel : Texts.SetupToBackup, canRemove: Destinations.Count > 0).With(folder));
        }

        _ = CheckAgainAsync();
    }

    private void Ask(int question)
    {
        (_question, HelpResult) = (question, null);
        Show();
    }

    private void Answer(bool yes)
    {
        switch (_question, yes)
        {
            case (0, true):
                Suggest(TaskPurpose.Same);
                break;
            case (2, true):
                Suggest(TaskPurpose.Backup);
                break;
            case (0 or 1, false):
                Ask(_question + 1);
                break;
            default:
                (_question, HelpResult) = (-1, Texts.SetupHelpCheckpoint);
                Show();
                break;
        }

        void Suggest(TaskPurpose purpose)
        {
            _question = -1;
            Purposes.Choose(purpose);
            Show();
        }
    }

    private SetupFolder NewFolder(string label, bool canRemove = false) =>
        new(label, OnFolder, Remove, NameDriveAsync) { CanRemove = canRemove };

    private void AddDrive()
    {
        Destinations.Add(NewFolder(Texts.SetupToBackup, canRemove: true));
        Show();
    }

    private void Remove(SetupFolder folder)
    {
        Destinations.Remove(folder);
        _ = CheckAgainAsync(); // another one may have been refused because of it
    }

    private void OnFolder() => _ = CheckAgainAsync();

    private void GoBack() => Go(Step switch
    {
        SetupStep.Times => Match is null ? SetupStep.Folders : SetupStep.Match,
        SetupStep.Match => SetupStep.Folders,
        _ => Step - 1,
    });

    private void Go(SetupStep step)
    {
        (Step, Error) = (step, null);
        Show();
    }

    private async Task ReadOffersAsync()
    {
        try
        {
            Offers = await Task.Run(_setup.Offers);
            Show();
        }
        catch (Exception)
        {
            // Every folder can still be chosen by its path.
        }
    }

    private bool AskDrive(Partition partition)
    {
        var dialog = new DriveDialogViewModel(partition);
        if (!_askDrive(dialog))
        {
            return false;
        }

        _named.Add((partition, new NewDrive(dialog.Name.Trim(), dialog.OffSite)));
        return true;
    }

    /// <summary>Finds out everything about the chosen folders. A later look replaces one that is still going on.</summary>
    private async Task LookAsync()
    {
        _look?.Cancel();
        using var look = CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);
        _look = look;
        Match = null;
        var folders = All.Where(f => f.Path.Length > 0).ToList();
        foreach (var folder in All)
        {
            folder.BeginLook();
        }

        BusyText = folders.Count > 0 ? Texts.SetupLooking : null;
        Show();
        try
        {
            while (true)
            {
                var (hasFirst, first, others, named) = (
                    First.Path.Length > 0, First.Chosen, Destinations.Where(d => d.Path.Length > 0).Select(d => d.Chosen).ToList(), _named.ToList());
                var (draft, stop) = (new TaskDraft(Name, Purpose, first, others) { KeepDays = KeepDays.Chosen!.Value }, look.Token);
                var found = await Task.Run(() => Look(draft, hasFirst, named, stop), stop);
                if (stop.IsCancellationRequested)
                {
                    return;
                }

                // A drive is asked for once; after that the user names it from the folder, or takes another.
                if (found.Select(f => f.Unnamed).FirstOrDefault(p => p is not null && !_refused.Contains(p)) is { } partition)
                {
                    if (!AskDrive(partition))
                    {
                        _refused.Add(partition);
                    }

                    if (stop.IsCancellationRequested)
                    {
                        return;
                    }

                    continue;
                }

                foreach (var (folder, finding) in folders.Zip(found))
                {
                    folder.Take(finding);
                }

                WarnOfOnlineOnly();
                break;
            }
        }
        catch (OperationCanceledException)
        {
            // A later look tells about the folders, or the setup was closed.
        }
        catch (Exception)
        {
            folders.ForEach(f => f.Take(new(f.Chosen, Error: Texts.RefusedCannotOpenProblem.With(f.Path))));
        }
        finally
        {
            if (_look == look)
            {
                _look = null;
                BusyText = null;
                Show();
            }
        }
    }

    /// <summary>Not for the thread of the user interface.</summary>
    private List<SetupFinding> Look(
        TaskDraft draft, bool hasFirst, IReadOnlyList<(Partition Partition, NewDrive Drive)> named, CancellationToken cancellationToken)
    {
        List<SetupFinding> found = [];
        if (hasFirst)
        {
            found.Add(Find(draft.Original, () => _setup.CheckOriginal(draft.Original.Path)));
            draft = draft with { Original = found[0].Folder };
        }

        var isFirstReady = hasFirst && found[0].Error is null;
        for (var i = 0; i < draft.Destinations.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var chosen = draft.Destinations[i];
            var refusal = isFirstReady ? Guard(chosen, () => _setup.Check(draft, chosen)) : null;
            if (refusal is { Reason: PlaceRefusal.WholeDrive, Suggestion: { } instead })
            {
                chosen = chosen with { Path = instead, IsNew = true };
                draft = draft with { Destinations = [.. draft.Destinations.Select((d, at) => at == i ? chosen : d)] };
                refusal = Guard(chosen, () => _setup.Check(draft, chosen));
            }

            if (refusal is { Side: PlaceSide.Source })
            {
                found[0] = found[0] with { Error = TextOf(refusal, draft.Original.Path) };
                refusal = null;
            }

            var finding = Find(chosen, () => refusal);
            draft = draft with { Destinations = [.. draft.Destinations.Select((d, at) => at == i ? finding.Folder : d)] };
            found.Add(isFirstReady && finding.Error is null ? Measured(finding, draft, i) : finding);
        }

        return found;

        SetupFinding Find(ChosenFolder folder, Func<FolderRefusal?> check)
        {
            if (Guard(folder, check) is { } refused)
            {
                return new(folder, Error: TextOf(refused, folder.Path));
            }

            var partition = _setup.NewDriveOf(folder.Path);
            var drive = named.LastOrDefault(n => n.Partition == partition).Drive;
            folder = folder with { Drive = partition is null ? null : drive };
            return partition is not null && drive is null
                ? new(folder, Unnamed: partition, Error: Texts.SetupDriveProblem.With(folder.Path))
                : new(folder, _setup.NameOf(folder), drive?.OffSite ?? _setup.IsOffSite(folder.Path));
        }

        SetupFinding Measured(SetupFinding finding, TaskDraft all, int at)
        {
            try
            {
                var measure = _setup.Measure(all, all.Destinations[at], cancellationToken);
                var name = finding.Place ?? $"“{finding.Folder.Path}”";
                if (measure.MissingInOriginal > 0)
                {
                    found[0] = found[0] with
                    {
                        Error = Texts.SetupRoomFirstProblem.With(found[0].Place ?? $"“{all.Original.Path}”", SizeText.Of(measure.MissingInOriginal)),
                    };
                }

                var error = measure.TooLarge is { } file ? Texts.SetupTooLargeProblem.With(name, file.Path, SizeText.Of(file.Size))
                    : measure.Missing > 0 ? Texts.SetupRoomProblem.With(
                        name, SizeText.Of(measure.Free ?? 0, isAvailable: true), SizeText.Of(measure.Needed), SizeText.Of(measure.Missing))
                    : null;
                return finding with { Measure = measure, Error = error };
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return finding with { Error = Texts.RefusedCannotOpenProblem.With(finding.Folder.Path) };
            }
        }

        // What cannot even be looked at cannot be used.
        static FolderRefusal? Guard(ChosenFolder folder, Func<FolderRefusal?> check)
        {
            try
            {
                return check();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return new FolderRefusal(PlaceRefusal.CannotOpen);
            }
        }
    }

    private static string TextOf(FolderRefusal refusal, string folder) => (refusal.Reason switch
    {
        PlaceRefusal.CannotWrite => Texts.RefusedCannotWriteProblem,
        PlaceRefusal.KnownElsewhere => Texts.RefusedKnownElsewhereProblem,
        PlaceRefusal.DriveUnsure => Texts.RefusedDriveUnsureProblem,
        PlaceRefusal.AlreadyUsed => Texts.RefusedAlreadyUsedProblem,
        PlaceRefusal.Overlaps => Texts.RefusedOverlapsProblem,
        PlaceRefusal.UsedByTask => Texts.RefusedUsedByTaskProblem,
        PlaceRefusal.Circle => Texts.RefusedCircleProblem,
        PlaceRefusal.WholeDrive => Texts.RefusedWholeDriveProblem,
        _ => Texts.RefusedCannotOpenProblem,
    }).With(folder, refusal.Task ?? "");

    /// <summary>They are files of the task, so they are told once.</summary>
    private void WarnOfOnlineOnly()
    {
        var count = Destinations.Max(d => d.Measure?.OnlineOnly ?? 0);
        First.Warn(count switch
        {
            0 => null,
            1 => Texts.SetupOnlineOnlyOne,
            _ => Texts.Format(Texts.SetupOnlineOnlyMany, count),
        });
    }

    private async Task CompareAsync()
    {
        using var compare = _compare = CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);
        var (draft, chosen) = (Draft, Match?.Answer?.Choice);
        var count = Destinations[0].Measure is { Files: var files } ? Texts.Format(Texts.SetupComparingOf, files) : Texts.SetupComparing;
        BusyText = count;
        Show();
        try
        {
            var comparison = await Task.Run(() => _setup.Compare(draft, Destinations[0].PlaceName, null, compare.Token), compare.Token);
            if (comparison is null)
            {
                Match = null;
                Go(SetupStep.Times);
                return;
            }

            Match = new MatchViewModel(
                comparison, First.FriendlyName, Destinations[0].FriendlyName, draft.KeepDays,
                open: (side, path) => _openVersion?.Invoke(side == Side.A ? draft.Original.Path : draft.Destinations[0].Path, path));
            Match.PropertyChanged += (_, _) => Show();
            if (chosen is { } again && Match.HasDifferences)
            {
                Match.Choices.Choose(again);
            }

            Go(SetupStep.Match);
        }
        catch (OperationCanceledException)
        {
            // The user stopped it, and is still at the folders.
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Destinations[0].Refuse(Texts.RefusedCannotOpenProblem.With(draft.Destinations[0].Path));
        }
        finally
        {
            (_compare, BusyText) = (null, null);
            Show();
        }
    }

    private void Summarize()
    {
        var (draft, isAsked) = (Draft, Modes.Chosen!.Value == TaskMode.OnRequest);
        var first = NameFor(First);
        var others = Destinations.Select(NameFor).Aggregate((all, one) => Texts.Format(Texts.SetupAnd, all, one));
        List<string> will =
        [
            Texts.Format(
                IsSame ? isAsked ? Texts.SetupWillSameAsked : Texts.SetupWillSame
                    : isAsked ? Texts.SetupWillBackupAsked : Texts.SetupWillBackup, first, others),
        ];
        if (!isAsked)
        {
            will.Add(Texts.SetupWillAway);
        }

        if (Match is { HasDifferences: true, Choices.Chosen: { } matched })
        {
            will.Add(Texts.Format(Texts.SetupWillMatch, matched.Text));
        }

        if (!isAsked)
        {
            will.Add(Texts.SetupNotAutomaticYet);
        }

        WillDo = string.Join(' ', will);
        Deleted = TaskTexts.DeletedOf(new CardSetup(draft.Name, Purpose, draft.KeepDays));
        Never = IsSame ? Texts.SetupNeverSame : Texts.Format(Texts.SetupNeverBackup, first);
        FirstRun = Destinations[0].Measure is { } measure
            ? Texts.Format(
                Destinations.Count > 1 ? Texts.SetupFirstEach : Texts.SetupFirst, LargeChangeViewModel.FilesOf(measure.Files), SizeText.Of(measure.Bytes))
            : "";

        // Two folders with one name are told apart by their paths.
        string NameFor(SetupFolder folder) =>
            All.Count(f => f.FriendlyName == folder.FriendlyName) > 1 ? $"“{folder.Path}”" : folder.FriendlyName;
    }

    private async Task StartAsync()
    {
        (_isStarting, Error) = (true, null);
        var (draft, answer) = (Draft, Match?.Answer);
        Show();
        try
        {
            var start = await Task.Run(() => _setup.Start(draft));
            if (start.Task is { } task)
            {
                IsDone = true;
                _started(task, answer);
                return;
            }

            var folder = Destinations.FirstOrDefault(d => d.Path == start.Folder) ?? First;
            folder.Refuse(TextOf(start.Refusal!, folder.Path));
            Go(SetupStep.Folders);
        }
        catch (Exception)
        {
            Error = Texts.SetupStartProblem.With(draft.Name);
        }
        finally
        {
            _isStarting = false;
            Show();
        }
    }

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        foreach (var command in new[] { _next, _back, _addDrive, _checkAgain, _stop, _answerYes, _answerNo })
        {
            command?.RaiseCanExecuteChanged();
        }
    }
}
