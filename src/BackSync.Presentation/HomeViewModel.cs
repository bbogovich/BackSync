using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>That the backup is late, as a notification (SCR-HOME-02.E3).</summary>
public sealed record Reminder(string Title, string Text);

/// <summary>Runs the backup, on a thread of its own.</summary>
public delegate RunResult BackupRun(IProgress<RunProgress> progress, CancellationToken cancellationToken);

/// <summary>The state behind the Home window and the icon beside the clock.</summary>
public sealed class HomeViewModel : INotifyPropertyChanged, IDisposable
{
    // What a notification of Windows can hold.
    private const int LongestReminder = 255;

    private static readonly TimeSpan LookEvery = TimeSpan.FromHours(1);

    private readonly BackupRun? _run;
    private readonly Func<bool, LinkFacts>? _read;
    private readonly Action? _reminded;
    private readonly TimeProvider _time;
    private readonly string? _storeNotice;
    private readonly RelayCommand _update;
    private readonly RelayCommand _answer;
    private readonly Action<IReadOnlyList<SetAsideFile>>? _deleteKept;
    private readonly Action<HeldChanges>? _agreeTo;
    private readonly Action<string>? _signIn;
    private readonly InUseRetries _retries;
    private readonly CancellationTokenSource _stop = new();
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Lock _reading = new();
    private ITimer? _clock;
    private int _isLooking;
    private Action? _agree;
    private Task? _running;

    // What everything shown is worked out from, by Show().
    private LinkFacts? _facts;
    private RunProgress? _progress;
    private RunResult? _result;
    private bool _hasBroken;

    /// <summary>Make it on the thread that shows it: changes are reported there.</summary>
    /// <param name="run">The backup, or null when BackSync cannot work; the notice then says why.</param>
    /// <param name="facts">
    /// Reads what the status is worked out from; with true it also looks for the folders, which can take long.
    /// Null when BackSync cannot work.
    /// </param>
    /// <param name="notice">What needs the user for as long as BackSync runs.</param>
    /// <param name="reminded">Told when the user has been told that the backup is late.</param>
    /// <param name="makeRoom">Deletes files set aside before their time; without it that is not offered.</param>
    /// <param name="agree">Told when the user agrees to what a held run asked about; without it that is not offered.</param>
    /// <param name="signIn">Lets the user sign in to the computer of a folder; without it that is not offered.</param>
    public HomeViewModel(
        BackupRun? run,
        Func<bool, LinkFacts>? facts,
        string originalFolder,
        string backupFolder,
        TimeProvider? time = null,
        string? notice = null,
        Action? reminded = null,
        Action<IReadOnlyList<SetAsideFile>>? makeRoom = null,
        Action<HeldChanges>? agree = null,
        Action<string>? signIn = null)
    {
        _run = run;
        _read = facts;
        _reminded = reminded;
        _time = time ?? TimeProvider.System;
        _storeNotice = notice;
        OriginalFolder = originalFolder;
        BackupFolder = backupFolder;
        _deleteKept = makeRoom;
        _agreeTo = agree;
        _signIn = signIn;
        _update = new RelayCommand(() => _ = UpdateAsync(), CanRun);
        _answer = new RelayCommand(() => _ = AnswerAsync(), () => AnswerText is not null && CanRun());
        _retries = new InUseRetries(_time, () => Post(() => _ = RunAsync(null, isRetry: true)));
        _facts = TryRead(look: false);
        Show();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The backup is late, and the user is to be told now; at most once a day.</summary>
    public event EventHandler<Reminder>? ReminderDue;

    public string OriginalFolder { get; }

    public string BackupFolder { get; }

    public LinkStatus Status { get; private set; }

    /// <summary>The most serious status of all that is not paused, for the title and the icon beside the clock.</summary>
    public LinkStatus Overall { get; private set; }

    /// <summary>The status in words.</summary>
    public string StatusText { get; private set; } = "";

    /// <summary>The text of the attention bar (SCR-HOME-01.E1), or null when there is none.</summary>
    public string? Notice { get; private set; }

    /// <summary>What happened, to what, and what to do; null when nothing needs the user.</summary>
    public string? Message { get; private set; }

    public bool IsRunning { get; private set; }

    public int ProgressPercent { get; private set; }

    /// <summary>How far the run is, when the status says something more serious; otherwise null.</summary>
    public string? ProgressText { get; private set; }

    public string Title => Overall == LinkStatus.UpToDate && Notice is null ? Texts.HomeTitleAllWell : Texts.HomeTitle;

    /// <summary>The task as one sentence, for screen readers.</summary>
    public string Announcement => $"{Texts.TaskName}, {Texts.TaskPurpose}, {StatusText}";

    public ICommand UpdateCommand => _update;

    /// <summary>
    /// What the button under the message does, or null when there is nothing to answer: it deletes files set aside
    /// (R-CPY-002.C5), replaces and removes files of the backup folder on the first run (R-BAK-001.C7), or opens the
    /// sign-in of Windows (R-PLC-003.C6).
    /// </summary>
    public string? AnswerText { get; private set; }

    public ICommand AnswerCommand => _answer;

    /// <summary>What the user must know about how BackSync's data was found (R-DAT-001.C3, C8).</summary>
    public static string? NoticeFor(StoreOpening opening) => opening.State switch
    {
        StoreState.StartedAgain => Format(Texts.NoticeStartedAgain, opening.DamagedCopy ?? opening.Path),
        StoreState.TooNew => Format(Texts.NoticeTooNew, opening.Path),
        StoreState.Unavailable => Format(Texts.NoticeUnavailable, opening.Path),
        _ => null,
    };

    /// <summary>Works the status out now and every hour, and tells when the backup is late (R-HLT-001.C5, C6).</summary>
    public void Start() => _clock ??= _time.CreateTimer(_ => Look(), null, TimeSpan.Zero, LookEvery);

    /// <summary>Works the status out now, for example after the computer has slept. It returns at once.</summary>
    public void Refresh() => _clock?.Change(TimeSpan.Zero, LookEvery);

    /// <summary>Shows what was noticed meanwhile, without looking for the folders. Not for the thread of the user interface.</summary>
    public void ReadAgain() => Publish(isReadable: true);

    /// <summary>Runs the backup, unless it is running or the app is ending.</summary>
    public Task UpdateAsync() => RunAsync(null);

    /// <summary>Does what the button under the message says, then runs the backup.</summary>
    public Task AnswerAsync()
    {
        var agree = _agree;
        return _answer.CanExecute(null) ? RunAsync(agree) : Task.CompletedTask;
    }

    /// <summary>
    /// Stops the run, allows no other, and waits until an unfinished copy is discarded.
    /// It may be called on the user-interface thread: the run never waits for that thread.
    /// </summary>
    /// <returns>Whether the run has ended.</returns>
    public bool StopAndWait(TimeSpan limit)
    {
        _stop.Cancel();
        _update.RaiseCanExecuteChanged();
        _answer.RaiseCanExecuteChanged();
        return _running is null || Task.WaitAny([_running], limit) == 0;
    }

    public void Dispose()
    {
        _clock?.Dispose();
        _retries.Dispose();
        _stop.Dispose();
    }

    private bool CanRun() => _run is not null && !IsRunning && !_stop.IsCancellationRequested;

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
    private void Publish(bool isReadable = true, bool mayRemind = false, Action? before = null)
    {
        lock (_reading)
        {
            // After a long look this reads again, because a run may have ended meanwhile.
            var facts = isReadable ? TryRead(look: false) : null;
            var remind = mayRemind && facts is not null && LinkHealth.ShouldRemind(facts, Now);
            if (remind)
            {
                try
                {
                    _reminded?.Invoke();
                }
                catch (Exception)
                {
                    // Telling the user matters more than remembering it.
                }
            }

            Post(() =>
            {
                before?.Invoke();
                _facts = facts;
                Show();
                if (remind)
                {
                    ReminderDue?.Invoke(this, new Reminder(Texts.ReminderTitle, ReminderText(facts!)));
                }
            });
        }
    }

    private LinkFacts? TryRead(bool look)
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

    private void Post(Action action)
    {
        if (_context is null)
        {
            action();
        }
        else
        {
            _context.Post(_ => action(), null);
        }
    }

    private async Task RunAsync(Action? before, bool isRetry = false)
    {
        if (_run is not { } run || !CanRun())
        {
            return;
        }

        if (!isRetry)
        {
            _retries.RunRequested();
        }

        IsRunning = true;
        _progress = null;
        Show();
        var progress = new PercentProgress(p => Post(() => ShowProgress(p)));
        _running = Task.Run(() =>
        {
            RunResult? result = null;
            try
            {
                before?.Invoke();
                result = run(progress, _stop.Token);
            }
            catch (Exception)
            {
                // Shown as a problem with a next step.
            }

            Publish(before: () => EndRun(result));
        });
        await _running;
    }

    private void EndRun(RunResult? result)
    {
        IsRunning = false;
        _hasBroken = result is null;
        _retries.RunEnded(result);

        // A run that was not started leaves the one before as the last.
        if (result?.Outcome != RunOutcome.NotStarted)
        {
            _result = result;
        }
    }

    private void ShowProgress(RunProgress progress)
    {
        if (IsRunning && progress.Total > 0)
        {
            _progress = progress;
            Show();
        }
    }

    /// <summary>Works out everything that is shown: the status from the facts and the clock, the texts from both and the last result.</summary>
    private void Show()
    {
        var facts = _facts is { } known ? known with { IsRunning = IsRunning, HasBroken = known.HasBroken || _hasBroken } : null;
        Status = facts is null ? LinkStatus.Problem : LinkHealth.StatusOf(facts, Now);
        Overall = facts is null ? LinkStatus.Problem : LinkHealth.Overall([facts], Now) ?? LinkStatus.Problem;
        ProgressPercent = _progress is { } p && IsRunning ? (int)(100L * p.Done / p.Total) : 0;
        var progress = _progress is { } files ? Format(Texts.StatusCopying, files.Done, files.Total) : Texts.StatusChecking;
        ProgressText = IsRunning && Status != LinkStatus.Working ? progress : null;
        StatusText = Status == LinkStatus.Working ? progress : TextOf(Status, facts);
        (Message, AnswerText, _agree) = IsRunning || _run is null ? default : Explain(facts);

        var late = facts is not null && !facts.IsPaused && LinkHealth.IsLate(facts, Now)
            ? LateText(facts, OriginalFolder, BackupFolder) : null;
        Notice = _storeNotice is not null && late is not null ? _storeNotice + "\n\n" + late : _storeNotice ?? late;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _update.RaiseCanExecuteChanged();
        _answer.RaiseCanExecuteChanged();
    }

    /// <summary>The status in words, with the time of the last complete check or, when that is no news, of the last success.</summary>
    private string TextOf(LinkStatus status, LinkFacts? facts)
    {
        var word = status switch
        {
            LinkStatus.NeedsYou => Texts.StatusNeedsYou,
            LinkStatus.NoBackupYet => Texts.StatusNoBackupYet,
            LinkStatus.Late => Texts.StatusLate,
            LinkStatus.UpToDateExcept => facts?.LastRun?.Skipped switch
            {
                null => Texts.StatusExceptSome,
                1 => Texts.StatusExceptOne,
                { } count => Format(Texts.StatusExceptMany, count),
            },
            LinkStatus.Paused => Texts.StatusPaused,
            LinkStatus.Away => Texts.StatusAway,
            LinkStatus.UpToDate => Texts.StatusUpToDate,
            _ => Texts.StatusProblem,
        };
        if (status is LinkStatus.UpToDate or LinkStatus.UpToDateExcept && (facts?.LastRun?.EndedUtc ?? facts?.LastSuccessUtc) is { } ended)
        {
            var local = Local(ended);
            return Format(local.Date == Local(Now).Date ? Texts.StatusCheckedAt : Texts.StatusCheckedOn, word, local);
        }

        return facts?.LastSuccessUtc is { } success ? Format(Texts.StatusLastSuccess, word, Local(success)) : word;
    }

    /// <summary>What happened and what to do, with the answer that can be given to it.</summary>
    private (string? Message, string? AnswerText, Action? Agree) Explain(LinkFacts? facts)
    {
        if (facts is null || facts.HasBroken)
        {
            return (Format(Texts.MessageUnexpected, BackupFolder), null, null);
        }

        if (facts.Away.Count > 0)
        {
            return ExplainAway(facts.Away);
        }

        // The result of this session says more than what is stored of it.
        return (facts.LastRun?.Outcome, _result) switch
        {
            (null, _) => (facts.LastSuccessUtc is null ? Format(Texts.MessageNeverRun, BackupFolder) : null, null, null),
            (RunOutcome.Complete, _) => default,
            (RunOutcome.CompleteWithSkips, { Skipped.Count: > 0 } result) => (Explain(result.Skipped), null, null),
            (RunOutcome.CompleteWithSkips, _) => (Format(Texts.MessageSkippedBefore, BackupFolder), null, null),
            (RunOutcome.Held, { Held: { } held }) => ExplainHeld(held),
            (RunOutcome.Held, _) => (Format(Texts.MessageHeldBefore, BackupFolder), null, null),
            (RunOutcome.Failed, { MissingBytes: > 0 } result) => ExplainNoRoom(result),
            (RunOutcome.Failed, { Outcome: RunOutcome.Failed }) => (Format(Texts.MessageFolderMissing, OriginalFolder, BackupFolder), null, null),
            (RunOutcome.Failed, _) => (Format(Texts.MessageFailedBefore, BackupFolder), null, null),
            _ => (Texts.MessageStopped, null, null),
        };
    }

    private (string? Message, string? AnswerText, Action? Agree) ExplainAway(IReadOnlyList<AwayFolder> away)
    {
        if (away.All(a => a.State == PlaceState.Away))
        {
            return (away.Count > 1
                ? Format(Texts.MessageAwayBoth, away[0].Folder, away[1].Folder)
                : Format(Texts.MessageAwayOne, away[0].Folder), null, null);
        }

        var message = string.Join("\n\n", away.Select(a => Format(
            a.State switch
            {
                PlaceState.Locked => Texts.MessageLocked,
                PlaceState.SignInNeeded => Texts.MessageSignIn,
                PlaceState.Blocked => Texts.MessageBlocked,
                PlaceState.Unsure => Texts.MessageUnsure,
                PlaceState.Released => Texts.MessageReleased,
                _ => Texts.MessageAwayPart,
            },
            a.Folder)));
        return _signIn is not null && away.FirstOrDefault(a => a.State == PlaceState.SignInNeeded) is { } refused
            ? (message, Texts.SignInButton, () => _signIn(refused.Folder))
            : (message, null, null);
    }

    private string LateText(LinkFacts facts, string original, string backup)
    {
        var days = LinkHealth.DaysWithoutSuccess(facts, Now);
        var next = facts.IsRunning ? Texts.LateNextStepRunning
            : facts.Away.Any(a => a.State is not (PlaceState.Away or PlaceState.Released)) ? Texts.LateNextStep // the message of the task says more
            : facts.Away.Count > 1 ? Texts.LateNextStepBoth
            : facts.Away.Any(a => a.Folder == OriginalFolder) ? Texts.LateNextStepOriginal
            : facts.Away.Count > 0 ? Texts.LateNextStepBackup
            : Texts.LateNextStep;
        return Format(
            facts.LastSuccessUtc is null ? Texts.LateNever : Texts.LateBackup, original, backup,
            days == 1 ? Texts.DaysOne : Format(Texts.DaysMany, days), next);
    }

    /// <summary>The sentence of the attention bar, with long folder names shortened so that the next step is not cut off.</summary>
    private string ReminderText(LinkFacts facts)
    {
        var longest = (LongestReminder - LateText(facts, "", "").Length) / 2;
        return LateText(facts, Shorten(OriginalFolder), Shorten(BackupFolder));

        // The drive is at the start and the folder's own name at the end.
        string Shorten(string path) => path.Length <= longest ? path : $"{path[..3]}…{path[^(longest - 4)..]}";
    }

    /// <summary>Why items were skipped: exactly when all have one reason that is known, otherwise what it may be.</summary>
    private string Explain(IReadOnlyList<SkippedPath> skipped)
    {
        var first = skipped[0].Path;
        if (skipped.All(s => s.Reason == SkipReason.InUse))
        {
            var next = _retries.IsWaiting ? Texts.InUseTriedAgain : Texts.InUseNextStep;
            return skipped.Count == 1
                ? Format(Texts.MessageInUseOne, first, next)
                : Format(Texts.MessageInUseMany, skipped.Count, first, next);
        }

        if (skipped.All(s => s.Reason == SkipReason.NoRoom))
        {
            return skipped.Count == 1
                ? Format(Texts.MessageNoRoomOne, first, BackupFolder)
                : Format(Texts.MessageNoRoomMany, skipped.Count, first, BackupFolder);
        }

        return skipped.Count == 1
            ? Format(Texts.MessageSkippedOne, first)
            : Format(Texts.MessageSkippedMany, skipped.Count, first);
    }

    private (string? Message, string? AnswerText, Action? Agree) ExplainNoRoom(RunResult result)
    {
        var message = Format(Texts.MessageNoRoomToStart, BackupFolder, SizeText.Of(result.MissingBytes));
        if (_deleteKept is null || result.Offer.Count == 0)
        {
            return (message, null, null);
        }

        var files = result.Offer.Count == 1 ? Texts.MakeRoomFilesOne : Format(Texts.MakeRoomFilesMany, result.Offer.Count);
        message += " " + Format(Texts.MakeRoomOffer, files, SizeText.Of(result.Offer.Sum(f => f.Size)));
        return (message, Format(Texts.MakeRoomButton, files), () => _deleteKept(result.Offer));
    }

    private (string? Message, string? AnswerText, Action? Agree) ExplainHeld(HeldChanges held)
    {
        var files = held.Count == 1 ? Texts.HeldFilesOne : Format(Texts.HeldFilesMany, held.Count);
        var message = Format(Texts.MessageHeld, BackupFolder, files, held.Replaced.Count, held.Removed.Count);
        return (message, _agreeTo is null ? null : Format(Texts.HeldButton, files), () => _agreeTo?.Invoke(held));
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, _time.LocalTimeZone);

    private static string Format(string text, params object[] values) =>
        string.Format(CultureInfo.CurrentCulture, text, values);

    /// <summary>Reports at once, and only when a whole percent more is done.</summary>
    private sealed class PercentProgress(Action<RunProgress> show) : IProgress<RunProgress>
    {
        private long _percent = -1;

        public void Report(RunProgress value)
        {
            var percent = value.Total == 0 ? 0 : 100L * value.Done / value.Total;
            if (percent != _percent)
            {
                _percent = percent;
                show(value);
            }
        }
    }
}
