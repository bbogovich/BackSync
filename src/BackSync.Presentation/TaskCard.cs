using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Runs the backup to every destination, on a thread of its own, and tells of each when it is done.</summary>
public delegate IReadOnlyList<DestinationRun> BackupRun(
    IProgress<RunProgress> progress, CancellationToken cancellationToken, Action<DestinationRun> ended);

/// <summary>One task on Home (SCR-HOME-01.E2): its runs, its destinations, and what it has to say.</summary>
public sealed class TaskCard : INotifyPropertyChanged, IDisposable
{
    private const double LeastPartToEstimate = 0.01;

    private static readonly TimeSpan LookEvery = TimeSpan.FromHours(1);
    private static readonly TimeSpan LeastTimeToEstimate = TimeSpan.FromSeconds(10);

    private readonly BackupRun? _run;
    private readonly Func<bool, IReadOnlyList<DestinationFacts>>? _read;
    private readonly Action<Guid>? _reminded;
    private readonly TimeProvider _time;
    private readonly RelayCommand _update;
    private readonly RelayCommand _stopRun;
    private readonly CancellationTokenSource _stop = new();
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Lock _reading = new();
    private ITimer? _clock;
    private bool _runsAgain;
    private int _isLooking;
    private Task? _running;
    private RunProgress? _progress;
    private TimeSpan? _timeLeft;
    private (long Start, double Part)? _firstProgress;
    private bool _isCatchingUp;
    private bool _isAutomatic;
    private bool _isHeld;

    // The run that is going on; the user can stop it alone.
    private CancellationTokenSource? _current;

    /// <summary>Make it on the thread that shows it: changes are reported there.</summary>
    /// <param name="run">The backup, or null when BackSync cannot work; the notice then says why.</param>
    /// <param name="facts">
    /// Reads what the status is worked out from; with true it also looks for the folders, which can take long.
    /// Null when BackSync cannot work.
    /// </param>
    /// <param name="backupFolder">What to show as the destination while the facts cannot be read.</param>
    /// <param name="reminded">Told when the user has been told that the backup to this destination is late.</param>
    /// <param name="makeRoom">Deletes files set aside before their time; without it that is not offered.</param>
    /// <param name="agree">Told when the user agrees to what a held run asked about; without it that is not offered.</param>
    /// <param name="signIn">Lets the user sign in to the computer of a folder; without it that is not offered.</param>
    /// <param name="notifier">Tells the user beside the clock; one of its own without it.</param>
    /// <param name="large">Carries out the answers about a large change; without it they are not offered.</param>
    /// <param name="match">Remembers how two folders are matched for the first time; without it that is not asked.</param>
    /// <param name="openVersion">Opens a copy of a file, given by its folder and its path in it.</param>
    /// <param name="setup">What the task is called and does; a backup without it.</param>
    /// <param name="tryAgain">
    /// Told on a thread of the clock when a destination is to be run once more, because files were in use; without it
    /// they wait for the next run.
    /// </param>
    public TaskCard(
        BackupRun? run,
        Func<bool, IReadOnlyList<DestinationFacts>>? facts,
        string originalFolder,
        string backupFolder,
        TimeProvider? time = null,
        Action<Guid>? reminded = null,
        Action<Guid, IReadOnlyList<SetAsideFile>>? makeRoom = null,
        Action<Guid, HeldChanges>? agree = null,
        Action<string>? signIn = null,
        Notifier? notifier = null,
        LargeChangeAnswers? large = null,
        Action<Guid, MatchAnswer>? match = null,
        CardSetup? setup = null,
        Action<string, string>? openVersion = null,
        Action<Guid>? tryAgain = null)
    {
        _run = run;
        _read = facts;
        _reminded = reminded;
        _time = time ?? TimeProvider.System;
        Notifier = notifier ?? new Notifier(_time);
        OriginalFolder = originalFolder;
        DeleteKept = makeRoom;
        AgreeTo = agree;
        SignIn = signIn;
        Large = large;
        MatchWith = match;
        OpenVersion = openVersion;
        TryAgain = tryAgain;
        Setup = setup ?? new CardSetup("", TaskPurpose.Backup, 30);
        _update = new RelayCommand(() => _ = UpdateAsync(), () => CanRun);
        _stopRun = new RelayCommand(StopRun, () => IsRunning && _current is { IsCancellationRequested: false });
        Backups = [new BackupLine(this, Guid.Empty, backupFolder)];
        Take(TryRead(look: false));
        Show();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>A question about a large change is to be shown (DLG-SAFE-02).</summary>
    public event EventHandler<LargeChangeViewModel>? QuestionOpened;

    /// <summary>How two folders are to be matched is to be asked (DLG-SETUP-04).</summary>
    public event EventHandler<MatchViewModel>? MatchOpened;

    /// <summary>Something may have changed that the card itself does not show. Raised on the thread that has read it.</summary>
    internal event Action? Published;

    internal CardSetup Setup { get; private set; }

    public string Name => Setup.Name;

    public string Purpose => TaskTexts.PurposeOf(Setup.Purpose);

    /// <summary>What happens to files that are changed or deleted.</summary>
    public string Rules => TaskTexts.RulesOf(Setup);

    /// <summary>What the first folder is called: neither folder of two that are kept the same is the original.</summary>
    public string FirstLabel => Setup.IsSame ? Texts.FirstFolderLabel : Texts.OriginalLabel;

    public string SecondLabel => Setup.Pick(Texts.BackupLabel, Texts.SecondFolderLabel, Texts.CheckpointsLabel);

    /// <summary>"Update now", or "Save one now" for checkpoints (I2).</summary>
    public string UpdateText => Setup.UpdateText;

    /// <summary>
    /// Told when a backup is late, at most once a day for each, and what a run ended with, if that is on the list of
    /// UXR-GEN-004.C1.
    /// </summary>
    public Notifier Notifier { get; }

    public string OriginalFolder { get; }

    /// <summary>The destinations (R-BAK-002). It is the same list, with the same lines, until one is added or removed.</summary>
    public IReadOnlyList<BackupLine> Backups { get; private set; }

    /// <summary>The most serious status of the destinations.</summary>
    public LinkStatus Status { get; private set; }

    /// <summary>The most serious status of all that is not paused, for the title and the icon beside the clock.</summary>
    public LinkStatus Overall { get; private set; }

    /// <summary>The status in words.</summary>
    public string StatusText { get; private set; } = "";

    public bool IsRunning { get; private set; }

    public int ProgressPercent { get; private set; }

    /// <summary>How far the run is, when the status says something more serious; otherwise null.</summary>
    public string? ProgressText { get; private set; }

    /// <summary>The file that is being copied now, or null.</summary>
    public string? CurrentFile => IsRunning ? _progress?.File : null;

    /// <summary>The task as one sentence, for screen readers.</summary>
    public string Announcement => $"{Name}, {Purpose}, {StatusText}";

    /// <summary>What the attention bar says about large changes, and about being late.</summary>
    internal IEnumerable<string> LargeNotices => Backups.Select(b => b.LargeNotice).OfType<string>();

    internal IEnumerable<string> LateNotices => Backups.Select(b => b.LateNotice).OfType<string>();

    internal bool HasLarge => Backups.Any(b => b.Large is not null);

    public ICommand UpdateCommand => _update;

    /// <summary>Stops the run that is going on; what is copied already is kept (F-RUN-2.C2).</summary>
    public ICommand StopCommand => _stopRun;

    internal Action<Guid, IReadOnlyList<SetAsideFile>>? DeleteKept { get; }

    internal Action<Guid, HeldChanges>? AgreeTo { get; }

    internal Action<string>? SignIn { get; }

    internal LargeChangeAnswers? Large { get; }

    internal Action<Guid, MatchAnswer>? MatchWith { get; }

    internal Action<string, string>? OpenVersion { get; }

    /// <summary>Whether BackSync can work at all.</summary>
    internal bool HasRun => _run is not null;

    internal Action<Guid>? TryAgain { get; }

    internal TimeProvider Time => _time;

    internal bool CanRun => _run is not null && !IsRunning && !_isHeld && !_stop.IsCancellationRequested;

    /// <summary>How far the run is, with the time left once it can be estimated (SCR-HOME-01.E4, S3).</summary>
    internal string Progress
    {
        get
        {
            if (_progress is not { } files)
            {
                return _isCatchingUp ? Texts.StatusCatchingUp : Texts.StatusChecking;
            }

            var done = Texts.Format(_isCatchingUp ? Texts.StatusCatchingUpFiles : Texts.StatusCopying, files.Done, files.Total);
            return _timeLeft is { } left ? $"{done} · {TextOf(left)}" : done;
        }
    }

    internal DateTime Now => _time.GetUtcNow().UtcDateTime;

    /// <summary>Works the status out now and every hour, and tells when the backup is late (R-HLT-001.C5, C6).</summary>
    public void Start() => _clock ??= _time.CreateTimer(_ => Look(), null, TimeSpan.Zero, LookEvery);

    /// <summary>Works the status out now, for example after the computer has slept. It returns at once.</summary>
    public void Refresh() => _clock?.Change(TimeSpan.Zero, LookEvery);

    /// <summary>Shows what was noticed meanwhile, without looking for the folders. Not for the thread of the user interface.</summary>
    public void ReadAgain() => Publish(isReadable: true);

    /// <summary>Runs the backup, unless it is running or the app is ending.</summary>
    public Task UpdateAsync() => RunAsync(null);

    /// <summary>The same, but after a run that nobody asked for, so that it is not taken for the one asked for now.</summary>
    internal async Task UpdateNextAsync()
    {
        while (_isAutomatic && IsRunning && _running is { } running)
        {
            await running;
        }

        await UpdateAsync();
    }

    /// <summary>
    /// Runs one destination that is due by itself (R-RUN-002.C1). The others keep what they say, with their questions.
    /// </summary>
    /// <param name="hasArrived">Whether one of its folders has just come back.</param>
    /// <param name="isRetry">Whether it is only for files that were in use.</param>
    /// <param name="run">Runs this destination alone.</param>
    /// <returns>False when it cannot start now.</returns>
    public async Task<bool> RunDueAsync(Guid link, bool hasArrived, bool isRetry, BackupRun run)
    {
        if (!CanRun || Backups.All(b => b.Id != link))
        {
            return false;
        }

        await RunAsync(null, run, link, hasArrived, isRetry);
        return true;
    }

    /// <summary>Shows what was changed in the task.</summary>
    internal void Take(SyncTask task)
    {
        Setup = new CardSetup(task.Name, task.Purpose, task.KeepDays, task.Repeat);
        Show();
    }

    /// <summary>Shows the question about a large change of this backup, or of the first that has one.</summary>
    /// <returns>Whether there was one that can be answered now.</returns>
    public bool OpenQuestion(Guid? link = null)
    {
        if (Backups.FirstOrDefault(b => b.Large is not null && (link is null || b.Id == link)) is not { Large: { } change } line
            || Large is not { } answers || !CanRun)
        {
            return false;
        }

        QuestionOpened?.Invoke(this, new LargeChangeViewModel(
            Setup, SideOf(line, change.Arose), SideOf(line, change.Arose == Side.A ? Side.B : Side.A), change,
            () => AnswerAsync(line, () => answers.Agree(line.Id, change)),
            () => AnswerAsync(line, () =>
            {
                line.PutsBack();
                _ = answers.PutBack(line.Id, change, _stop.Token);
            })));
        return true;
    }

    /// <summary>Asks how the two folders are to be matched, when a run waits for that.</summary>
    /// <returns>Whether it did.</returns>
    public bool OpenMatch(Guid? link = null)
    {
        if (Backups.FirstOrDefault(b => b.Match is not null && (link is null || b.Id == link)) is not { Match: { } comparison } line
            || MatchWith is not { } remember || !CanRun)
        {
            return false;
        }

        MatchOpened?.Invoke(this, new MatchViewModel(
            comparison, $"“{OriginalFolder}”", $"“{line.Folder}”", Setup.KeepDays,
            answer => AnswerAsync(line, () => remember(line.Id, answer)), (side, path) => OpenVersion?.Invoke(SideOf(line, side), path), _time.LocalTimeZone));
        return true;
    }

    /// <summary>Carries out an answer about a file: at once, or after the run that is going on.</summary>
    internal void RunSoon()
    {
        _runsAgain = IsRunning;
        if (!_runsAgain)
        {
            _ = RunAsync(null);
        }
    }

    internal string SideOf(BackupLine line, Side side) => side == Side.A ? OriginalFolder : line.Folder;

    /// <summary>A run may have started since the question was opened: the answer waits for its end.</summary>
    private async Task AnswerAsync(BackupLine line, Action answer)
    {
        while (IsRunning && _running is { } running)
        {
            await running;
        }

        Notifier.Forget(LargeKey(line.Id));
        await RunAsync(answer);
    }

    private static object LargeKey(Guid link) => (link, "large change");

    /// <summary>
    /// Stops the run, allows no other, and waits until an unfinished copy is discarded.
    /// It may be called on the user-interface thread: the run never waits for that thread.
    /// </summary>
    /// <returns>Whether the run has ended.</returns>
    public bool StopAndWait(TimeSpan limit)
    {
        Stop();
        return _running is null || Task.WaitAny([_running], limit) == 0;
    }

    /// <summary>Stops the run and allows no other.</summary>
    internal void Stop()
    {
        _stop.Cancel();
        RaiseCanExecuteChanged();
    }

    private void StopRun()
    {
        _runsAgain = false;
        _current?.Cancel();
        RaiseCanExecuteChanged();
    }

    /// <summary>Stops the run and waits until it has ended; no other starts before <see cref="Release"/>.</summary>
    internal async Task HoldAsync()
    {
        _isHeld = true;
        StopRun();
        if (_running is { } running)
        {
            await running;
        }

        Show();
    }

    internal void Release()
    {
        _isHeld = false;
        Show();
    }

    public void Dispose()
    {
        _clock?.Dispose();
        foreach (var line in Backups)
        {
            line.Dispose();
        }

        _stop.Dispose();
    }

    /// <summary>
    /// Called by the clock, on a thread of its own. A folder on a network can take long to answer, or never does:
    /// the clock counts all the same.
    /// </summary>
    private void Look()
    {
        Post(Show);
        if (Interlocked.Exchange(ref _isLooking, 1) != 0)
        {
            Publish(mayRemind: true);
            return;
        }

        try
        {
            Publish(isReadable: TryRead(look: true) is not null, mayRemind: true);
        }
        finally
        {
            Volatile.Write(ref _isLooking, 0);
        }
    }

    /// <summary>Reads what is known now and shows it. Whoever reads last also shows last.</summary>
    private void Publish(bool isReadable = true, bool mayRemind = false, Action? before = null, Action? after = null)
    {
        lock (_reading)
        {
            // After a long look this reads again, because a run may have ended meanwhile.
            var facts = isReadable ? TryRead(look: false) : null;
            var late = mayRemind && facts is not null
                ? facts.Where(f => LinkHealth.ShouldRemind(f.Facts, Now)).Select(f => f.LinkId).ToList() : [];
            foreach (var id in late)
            {
                try
                {
                    _reminded?.Invoke(id);
                }
                catch (Exception)
                {
                    // Telling the user matters more than remembering it.
                }
            }

            Post(() =>
            {
                Take(facts);
                before?.Invoke();
                Show();
                foreach (var line in Backups.Where(b => late.Contains(b.Id)))
                {
                    Notifier.Tell(new Notification(NotificationKind.LateOrProblem, Setup.Pick(Texts.ReminderTitle, Texts.ReminderTitleSame, Texts.ReminderTitleCheckpoint), line.ReminderText(), line.Id));
                }

                after?.Invoke();
            });
        }

        Published?.Invoke();
    }

    private IReadOnlyList<DestinationFacts>? TryRead(bool look)
    {
        try
        {
            return _read?.Invoke(look);
        }
        catch (Exception)
        {
            return null; // shown as a problem
        }
    }

    private void Post(Action action) => _context.Do(action);

    /// <param name="before">Done first, on the thread of the run.</param>
    internal Task RunAsync(Action? before) =>
        _run is { } run && CanRun ? RunAsync(before, run, null, false, false) : Task.CompletedTask;

    /// <param name="only">The destination that is run by itself; null when the user asked, for all.</param>
    private async Task RunAsync(Action? before, BackupRun run, Guid? only, bool hasArrived, bool isRetry)
    {
        IsRunning = true;
        _isAutomatic = only is not null;
        _isCatchingUp = hasArrived;
        ClearProgress();
        foreach (var line in Backups)
        {
            if (only is null || line.Id == only)
            {
                line.Begin(isRetry);
            }
            else
            {
                line.HasEnded = true; // it has no part in this run
            }
        }

        using var current = _current = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        Show();
        var progress = new SteadyProgress(p => Post(() => ShowProgress(p)), _time);
        _running = Task.Run(() =>
        {
            IReadOnlyList<DestinationRun>? runs = null;
            try
            {
                before?.Invoke();
            }
            catch (Exception)
            {
                // The run finds out what is still in the way of this destination; the others do not wait for it.
            }

            try
            {
                runs = run(progress, current.Token, ended => Publish(before: () => EndLine(ended)));
            }
            catch (Exception)
            {
                // Shown as a problem with a next step.
            }

            Publish(before: () => EndRun(runs), after: () => TellEnd(runs));
        });
        await _running;
        if (_current == current)
        {
            _current = null;
        }

        if (_runsAgain && !IsRunning)
        {
            _runsAgain = false;
            await RunAsync(null);
        }
    }

    /// <summary>One destination is done; the next one starts.</summary>
    private void EndLine(DestinationRun run)
    {
        ClearProgress();
        Backups.FirstOrDefault(b => b.Id == run.LinkId)?.End(run);
    }

    /// <param name="runs">Null when an error ended all of them.</param>
    private void EndRun(IReadOnlyList<DestinationRun>? runs)
    {
        IsRunning = false;
        if (runs is null)
        {
            foreach (var line in Backups.Where(b => !b.HasEnded))
            {
                line.Break();
            }
        }
    }

    /// <summary>What the user is told beside the clock when a run has ended (R-UI-002.C3); its questions are told as one.</summary>
    /// <param name="runs">Null when an error ended all of them.</param>
    private void TellEnd(IReadOnlyList<DestinationRun>? runs)
    {
        var ended = runs ?? [];
        var asked = ended.SelectMany(r => (r.Result?.Questions ?? []).Select(q => (r.LinkId, Question: q))).ToList();
        var held = ended.Where(r => r.Result?.Outcome == RunOutcome.Held).ToList();
        if (Notification.ForQuestions([.. asked.Select(a => a.Question)], held, Setup, OriginalFolder) is { } questions)
        {
            Notifier.Tell(
                questions,
                [
                    .. asked.Select(a => (a.LinkId, a.Question.Path)),
                    .. held.Select(r => r.Result!.Large.Count > 0 ? LargeKey(r.LinkId) : (r.LinkId, "")),
                ]);
        }

        foreach (var line in Backups)
        {
            var run = ended.FirstOrDefault(r => r.LinkId == line.Id);
            if (run is null ? runs is null && !line.HasEnded : run.Result is null or { Outcome: RunOutcome.Failed })
            {
                // One that is repeated fails each day until somebody helps: that is told once, and the card keeps saying it.
                if (!(_isAutomatic && Setup.Repeat is not null && line.HadFailed))
                {
                    Notifier.Tell(Notification.ForProblem(line.Id, line.Folder, Setup), line.Id);
                }
            }
            else if (run is not null && line.HasCaughtUp(run) && !Setup.IsCheckpoint)
            {
                Notifier.Tell(Notification.ForCaughtUp(line.Id, line.Folder));
            }
        }
    }

    private void ShowProgress(RunProgress progress)
    {
        if (IsRunning && progress.Total > 0)
        {
            _progress = progress;
            _firstProgress ??= (_time.GetTimestamp(), PartOf(progress));
            _timeLeft = Estimate(progress);
            Show();
        }
    }

    private void ClearProgress() => (_progress, _firstProgress, _timeLeft) = (null, null, null);

    /// <summary>How much is done, from 0 to 1. The bytes say more than the files, when there are any to copy.</summary>
    private static double PartOf(RunProgress progress) => progress.TotalBytes > 0
        ? (double)progress.DoneBytes / progress.TotalBytes : (double)progress.Done / progress.Total;

    /// <summary>The time left at the speed so far; null while too little is done to tell.</summary>
    private TimeSpan? Estimate(RunProgress progress)
    {
        var (start, before) = _firstProgress!.Value;
        var (elapsed, now) = (_time.GetElapsedTime(start), PartOf(progress));
        return elapsed >= LeastTimeToEstimate && now - before >= LeastPartToEstimate
            ? elapsed * Math.Min((1 - now) / (now - before), 1 / LeastPartToEstimate) : null;
    }

    private static string TextOf(TimeSpan left)
    {
        var minutes = (int)Math.Round(left.TotalMinutes);
        return left < TimeSpan.FromMinutes(1) ? Texts.TimeLeftLess
            : minutes == 1 ? Texts.TimeLeftOne
            : minutes < 100 ? Texts.Format(Texts.TimeLeftMinutes, minutes)
            : Texts.Format(Texts.TimeLeftHours, (int)Math.Round(left.TotalHours));
    }

    /// <summary>Gives each line its facts; null when they cannot be read. A line is kept, because it can have the keyboard focus.</summary>
    private void Take(IReadOnlyList<DestinationFacts>? facts)
    {
        if (facts is not null && !facts.Select(f => f.LinkId).SequenceEqual(Backups.Select(b => b.Id)))
        {
            Backups = [.. facts.Select(f => Backups.FirstOrDefault(b => b.Id == f.LinkId) ?? new BackupLine(this, f.LinkId, f.Folder))];
        }

        for (var i = 0; i < Backups.Count; i++)
        {
            Backups[i].Take(facts?[i]);
        }
    }

    /// <summary>Works out everything that is shown: the lines from their facts and the clock, and the rest from the lines.</summary>
    private void Show()
    {
        // The destinations run one after the other, in this order.
        var running = IsRunning ? Backups.FirstOrDefault(b => !b.HasEnded) : null;
        foreach (var line in Backups)
        {
            line.Show(line == running);
        }

        // Of several with this status, the one that has waited longest.
        var first = Backups.MinBy(b => (b.Status, b.Facts?.LastSuccessUtc))!;
        (Status, StatusText) = (first.Status, first.StatusText);
        Overall = Backups.Any(b => b.Facts is null) ? LinkStatus.Problem
            : LinkHealth.Overall(Backups.Select(b => b.Facts!), Now) ?? LinkStatus.Problem;
        ProgressPercent = _progress is { } p && IsRunning ? (int)(100 * PartOf(p)) : 0;
        ProgressText = IsRunning && Status != LinkStatus.Working ? Progress : null;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        RaiseCanExecuteChanged();
    }

    private void RaiseCanExecuteChanged()
    {
        _update.RaiseCanExecuteChanged();
        _stopRun.RaiseCanExecuteChanged();
        foreach (var line in Backups)
        {
            line.RaiseCanExecuteChanged();
        }
    }

    /// <summary>Another text after each run, and when a place has come or gone.</summary>
    internal string PlacesSeen => string.Join('|', Backups.Select(b =>
        $"{b.Id} {b.Facts?.LastRun?.EndedUtc:O} {string.Join(',', b.Facts?.Away.Select(a => a.Folder) ?? [])}"));

    internal DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, _time.LocalTimeZone);

    /// <summary>Reports at once: when a whole percent more is done, and every second (R-RUN-002.C7).</summary>
    private sealed class SteadyProgress(Action<RunProgress> show, TimeProvider time) : IProgress<RunProgress>
    {
        private static readonly TimeSpan Longest = TimeSpan.FromSeconds(1);

        private int _percent = -1;
        private long _last;

        public void Report(RunProgress value)
        {
            var percent = value.Total == 0 ? 0 : (int)(100 * PartOf(value));
            if (percent != _percent || time.GetElapsedTime(_last) >= Longest)
            {
                (_percent, _last) = (percent, time.GetTimestamp());
                show(value);
            }
        }
    }
}
