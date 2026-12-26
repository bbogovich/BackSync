using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The status of the task (ST-1), as far as it is known.</summary>
public enum StatusKind
{
    NotChecked,
    Working,
    UpToDate,
    UpToDateExcept,
    Away,
    Problem,

    /// <summary>A question is waiting.</summary>
    NeedsYou,
}

/// <summary>Runs the backup, on a thread of its own.</summary>
public delegate RunResult BackupRun(IProgress<RunProgress> progress, CancellationToken cancellationToken);

/// <summary>The state behind the Home window and the icon beside the clock.</summary>
public sealed class HomeViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly BackupRun? _run;
    private readonly TimeProvider _time;
    private readonly RelayCommand _update;
    private readonly RelayCommand _answer;
    private readonly Action<IReadOnlyList<SetAsideFile>>? _deleteKept;
    private readonly Action<HeldChanges>? _agreeTo;
    private readonly InUseRetries _retries;
    private readonly CancellationTokenSource _stop = new();
    private SynchronizationContext? _context;
    private Action? _agree;
    private Task<RunResult>? _running;

    /// <param name="run">The backup, or null when BackSync cannot work; the notice then says why.</param>
    /// <param name="notice">What needs the user for as long as BackSync runs.</param>
    /// <param name="lastSuccessUtc">The end of the last complete run before BackSync was started.</param>
    /// <param name="makeRoom">Deletes files set aside before their time; without it that is not offered.</param>
    /// <param name="agree">Told when the user agrees to what a held run asked about; without it that is not offered.</param>
    public HomeViewModel(
        BackupRun? run,
        string originalFolder,
        string backupFolder,
        TimeProvider? time = null,
        string? notice = null,
        DateTime? lastSuccessUtc = null,
        Action<IReadOnlyList<SetAsideFile>>? makeRoom = null,
        Action<HeldChanges>? agree = null)
    {
        _run = run;
        _time = time ?? TimeProvider.System;
        OriginalFolder = originalFolder;
        BackupFolder = backupFolder;
        Notice = notice;
        if (run is null)
        {
            Status = StatusKind.Problem;
            StatusText = Texts.StatusProblem;
        }
        else if (lastSuccessUtc is { } last)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(last, _time.LocalTimeZone);
            StatusText = Format(Texts.StatusLastSuccess, Texts.StatusNotChecked, local);
        }

        _deleteKept = makeRoom;
        _agreeTo = agree;
        _update = new RelayCommand(() => _ = UpdateAsync(), CanRun);
        _answer = new RelayCommand(() => _ = AnswerAsync(), () => AnswerText is not null && CanRun());
        _retries = new InUseRetries(_time, TryAgain);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string OriginalFolder { get; }

    public string BackupFolder { get; }

    public StatusKind Status { get; private set; } = StatusKind.NotChecked;

    /// <summary>The status in words.</summary>
    public string StatusText { get; private set; } = Texts.StatusNotChecked;

    /// <summary>The text of the attention bar (SCR-HOME-01.E1), or null when there is none.</summary>
    public string? Notice { get; }

    /// <summary>What happened, to what, and what to do; null when nothing needs the user.</summary>
    public string? Message { get; private set; }

    public bool IsRunning { get; private set; }

    public int ProgressPercent { get; private set; }

    public string Title => Status == StatusKind.UpToDate && Notice is null ? Texts.HomeTitleAllWell : Texts.HomeTitle;

    /// <summary>The task as one sentence, for screen readers.</summary>
    public string Announcement => $"{Texts.TaskName}, {Texts.TaskPurpose}, {StatusText}";

    public ICommand UpdateCommand => _update;

    /// <summary>
    /// What the button under the message does, or null when there is nothing to answer: it deletes files set aside
    /// (R-CPY-002.C5), or replaces and removes files of the backup folder on the first run (R-BAK-001.C7).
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
        _retries.Dispose();
        _stop.Dispose();
    }

    private bool CanRun() => _run is not null && !IsRunning && !_stop.IsCancellationRequested;

    /// <summary>Called by the timer, on a thread of its own.</summary>
    private void TryAgain()
    {
        if (_context is { } context)
        {
            context.Post(_ => _ = RunAsync(null, isRetry: true), null);
        }
        else
        {
            _ = RunAsync(null, isRetry: true);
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

        _context = SynchronizationContext.Current;
        IsRunning = true;
        ProgressPercent = 0;
        Show(StatusKind.Working, Texts.StatusChecking);
        var progress = new ContextProgress(ShowProgress);
        _running = Task.Run(() =>
        {
            before?.Invoke();
            return run(progress, _stop.Token);
        });
        RunResult? result = null;
        try
        {
            result = await _running;
        }
        catch (Exception)
        {
            // Shown below as a problem with a next step.
        }

        IsRunning = false;
        _retries.RunEnded(result);
        ShowResult(result);
    }

    private void ShowProgress(RunProgress progress)
    {
        if (!IsRunning || progress.Total == 0)
        {
            return;
        }

        ProgressPercent = (int)(100L * progress.Done / progress.Total);
        Show(StatusKind.Working, Format(Texts.StatusCopying, progress.Done, progress.Total));
    }

    private void ShowResult(RunResult? result)
    {
        switch (result?.Outcome)
        {
            case RunOutcome.Complete:
                Show(StatusKind.UpToDate, WithTime(Texts.StatusUpToDate));
                break;
            case RunOutcome.CompleteWithSkips when result.Skipped.Count == 1:
                Show(StatusKind.UpToDateExcept, WithTime(Texts.StatusExceptOne), Explain(result.Skipped));
                break;
            case RunOutcome.CompleteWithSkips:
                Show(
                    StatusKind.UpToDateExcept,
                    WithTime(Format(Texts.StatusExceptMany, result.Skipped.Count)),
                    Explain(result.Skipped));
                break;
            case RunOutcome.Stopped:
                Show(StatusKind.NotChecked, Texts.StatusStopped);
                break;
            case RunOutcome.Held when result.Held is { } held:
                ShowHeld(held);
                break;
            case RunOutcome.Failed when result.MissingBytes > 0:
                ShowNoRoom(result);
                break;
            case RunOutcome.Failed:
                Show(StatusKind.Problem, Texts.StatusProblem, Format(Texts.MessageFolderMissing, OriginalFolder, BackupFolder));
                break;
            case RunOutcome.NotStarted when result.Away is [var one]:
                Show(StatusKind.Away, Texts.StatusAway, Format(Texts.MessageAwayOne, one));
                break;
            case RunOutcome.NotStarted when result.Away is [var one, var other, ..]:
                Show(StatusKind.Away, Texts.StatusAway, Format(Texts.MessageAwayBoth, one, other));
                break;
            default:
                Show(StatusKind.Problem, Texts.StatusProblem, Format(Texts.MessageUnexpected, BackupFolder));
                break;
        }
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

    private void ShowNoRoom(RunResult result)
    {
        var message = Format(Texts.MessageNoRoomToStart, BackupFolder, SizeText(result.MissingBytes));
        if (_deleteKept is null || result.Offer.Count == 0)
        {
            Show(StatusKind.Problem, Texts.StatusProblem, message);
            return;
        }

        var files = result.Offer.Count == 1 ? Texts.MakeRoomFilesOne : Format(Texts.MakeRoomFilesMany, result.Offer.Count);
        message += " " + Format(Texts.MakeRoomOffer, files, SizeText(result.Offer.Sum(f => f.Size)));
        Show(StatusKind.Problem, Texts.StatusProblem, message, Format(Texts.MakeRoomButton, files), () => _deleteKept(result.Offer));
    }

    private void ShowHeld(HeldChanges held)
    {
        var files = held.Count == 1 ? Texts.HeldFilesOne : Format(Texts.HeldFilesMany, held.Count);
        var message = Format(Texts.MessageHeld, BackupFolder, files, held.Replaced.Count, held.Removed.Count);
        Show(
            StatusKind.NeedsYou, Texts.StatusNeedsYou, message, _agreeTo is null ? null : Format(Texts.HeldButton, files),
            () => _agreeTo?.Invoke(held));
    }

    /// <summary>A size as Windows writes it, rounded up so that what is asked for is enough.</summary>
    private static string SizeText(long bytes)
    {
        string[] units = ["KB", "MB", "GB", "TB"];
        var size = bytes / 1024.0;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        size = unit == 0 ? Math.Ceiling(size) : Math.Ceiling(size * 10) / 10;
        return $"{size.ToString("0.#", CultureInfo.CurrentCulture)} {units[unit]}";
    }

    private void Show(
        StatusKind status, string text, string? message = null, string? answerText = null, Action? agree = null)
    {
        AnswerText = answerText;
        _agree = agree;
        Status = status;
        StatusText = text;
        Message = message;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _update.RaiseCanExecuteChanged();
        _answer.RaiseCanExecuteChanged();
    }

    private string WithTime(string status) => Format(Texts.StatusCheckedAt, status, _time.GetLocalNow());

    private static string Format(string text, params object[] values) =>
        string.Format(CultureInfo.CurrentCulture, text, values);

    /// <summary>
    /// Reports on the thread the run was started from. Unlike <see cref="Progress{T}"/> it reports at once
    /// when there is no such thread, and only when a whole percent more is done.
    /// </summary>
    private sealed class ContextProgress(Action<RunProgress> show) : IProgress<RunProgress>
    {
        private readonly SynchronizationContext? _context = SynchronizationContext.Current;
        private long _percent = -1;

        public void Report(RunProgress value)
        {
            var percent = value.Total == 0 ? 0 : 100L * value.Done / value.Total;
            if (percent == _percent)
            {
                return;
            }

            _percent = percent;
            if (_context is null)
            {
                show(value);
            }
            else
            {
                _context.Post(_ => show(value), null);
            }
        }
    }
}
