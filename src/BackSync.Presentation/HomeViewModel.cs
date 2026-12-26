using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>That the backup is late, as a notification (SCR-HOME-02.E3).</summary>
public sealed record Reminder(string Title, string Text);

/// <summary>Runs the backup to every destination, on a thread of its own, and tells of each when it is done.</summary>
public delegate IReadOnlyList<DestinationRun> BackupRun(
    IProgress<RunProgress> progress, CancellationToken cancellationToken, Action<DestinationRun> ended);

/// <summary>The state behind the Home window and the icon beside the clock.</summary>
public sealed class HomeViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly TimeSpan LookEvery = TimeSpan.FromHours(1);

    private readonly BackupRun? _run;
    private readonly Func<bool, IReadOnlyList<DestinationFacts>>? _read;
    private readonly Action<Guid>? _reminded;
    private readonly TimeProvider _time;
    private readonly string? _storeNotice;
    private readonly RelayCommand _update;
    private readonly InUseRetries _retries;
    private readonly CancellationTokenSource _stop = new();
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Lock _reading = new();
    private ITimer? _clock;
    private int _isLooking;
    private Task? _running;
    private RunProgress? _progress;

    /// <summary>Make it on the thread that shows it: changes are reported there.</summary>
    /// <param name="run">The backup, or null when BackSync cannot work; the notice then says why.</param>
    /// <param name="facts">
    /// Reads what the status is worked out from; with true it also looks for the folders, which can take long.
    /// Null when BackSync cannot work.
    /// </param>
    /// <param name="backupFolder">What to show as the destination while the facts cannot be read.</param>
    /// <param name="notice">What needs the user for as long as BackSync runs.</param>
    /// <param name="reminded">Told when the user has been told that the backup to this destination is late.</param>
    /// <param name="makeRoom">Deletes files set aside before their time; without it that is not offered.</param>
    /// <param name="agree">Told when the user agrees to what a held run asked about; without it that is not offered.</param>
    /// <param name="signIn">Lets the user sign in to the computer of a folder; without it that is not offered.</param>
    public HomeViewModel(
        BackupRun? run,
        Func<bool, IReadOnlyList<DestinationFacts>>? facts,
        string originalFolder,
        string backupFolder,
        TimeProvider? time = null,
        string? notice = null,
        Action<Guid>? reminded = null,
        Action<Guid, IReadOnlyList<SetAsideFile>>? makeRoom = null,
        Action<Guid, HeldChanges>? agree = null,
        Action<string>? signIn = null)
    {
        _run = run;
        _read = facts;
        _reminded = reminded;
        _time = time ?? TimeProvider.System;
        _storeNotice = notice;
        OriginalFolder = originalFolder;
        DeleteKept = makeRoom;
        AgreeTo = agree;
        SignIn = signIn;
        _update = new RelayCommand(() => _ = UpdateAsync(), () => CanRun);
        _retries = new InUseRetries(_time, () => Post(() => _ = RunAsync(null, isRetry: true)));
        Backups = [new BackupLine(this, Guid.Empty, backupFolder)];
        Take(TryRead(look: false));
        Show();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The backup to one destination is late, and the user is to be told now; at most once a day for each.</summary>
    public event EventHandler<Reminder>? ReminderDue;

    public string OriginalFolder { get; }

    /// <summary>The destinations (R-BAK-002). It is the same list, with the same lines, until one is added or removed.</summary>
    public IReadOnlyList<BackupLine> Backups { get; private set; }

    /// <summary>The most serious status of the destinations.</summary>
    public LinkStatus Status { get; private set; }

    /// <summary>The most serious status of all that is not paused, for the title and the icon beside the clock.</summary>
    public LinkStatus Overall { get; private set; }

    /// <summary>The status in words.</summary>
    public string StatusText { get; private set; } = "";

    /// <summary>The text of the attention bar (SCR-HOME-01.E1), or null when there is none.</summary>
    public string? Notice { get; private set; }

    public bool IsRunning { get; private set; }

    public int ProgressPercent { get; private set; }

    /// <summary>How far the run is, when the status says something more serious; otherwise null.</summary>
    public string? ProgressText { get; private set; }

    public string Title => Overall == LinkStatus.UpToDate && Notice is null ? Texts.HomeTitleAllWell : Texts.HomeTitle;

    /// <summary>The task as one sentence, for screen readers.</summary>
    public string Announcement => $"{Texts.TaskName}, {Texts.TaskPurpose}, {StatusText}";

    public ICommand UpdateCommand => _update;

    internal Action<Guid, IReadOnlyList<SetAsideFile>>? DeleteKept { get; }

    internal Action<Guid, HeldChanges>? AgreeTo { get; }

    internal Action<string>? SignIn { get; }

    /// <summary>Whether BackSync can work at all.</summary>
    internal bool HasRun => _run is not null;

    /// <summary>Whether files in use are tried again by themselves.</summary>
    internal bool IsRetrying => _retries.IsWaiting;

    internal bool CanRun => _run is not null && !IsRunning && !_stop.IsCancellationRequested;

    internal string Progress => _progress is { } files ? Format(Texts.StatusCopying, files.Done, files.Total) : Texts.StatusChecking;

    internal DateTime Now => _time.GetUtcNow().UtcDateTime;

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

    /// <summary>
    /// Stops the run, allows no other, and waits until an unfinished copy is discarded.
    /// It may be called on the user-interface thread: the run never waits for that thread.
    /// </summary>
    /// <returns>Whether the run has ended.</returns>
    public bool StopAndWait(TimeSpan limit)
    {
        _stop.Cancel();
        RaiseCanExecuteChanged();
        return _running is null || Task.WaitAny([_running], limit) == 0;
    }

    public void Dispose()
    {
        _clock?.Dispose();
        _retries.Dispose();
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
    private void Publish(bool isReadable = true, bool mayRemind = false, Action? before = null)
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
                    ReminderDue?.Invoke(this, new Reminder(Texts.ReminderTitle, line.ReminderText()));
                }
            });
        }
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

    /// <param name="before">Done first, on the thread of the run.</param>
    internal async Task RunAsync(Action? before, bool isRetry = false)
    {
        if (_run is not { } run || !CanRun)
        {
            return;
        }

        if (!isRetry)
        {
            _retries.RunRequested();
        }

        IsRunning = true;
        _progress = null;
        foreach (var line in Backups)
        {
            line.HasEnded = false;
        }

        Show();
        var progress = new PercentProgress(p => Post(() => ShowProgress(p)));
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
                runs = run(progress, _stop.Token, ended => Publish(before: () => EndLine(ended)));
            }
            catch (Exception)
            {
                // Shown as a problem with a next step.
            }

            Publish(before: () => EndRun(runs));
        });
        await _running;
    }

    /// <summary>One destination is done; the next one starts.</summary>
    private void EndLine(DestinationRun run)
    {
        _progress = null;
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

        _retries.RunEnded(runs?.Select(r => r.Result).FirstOrDefault(r => r?.Skipped.Any(s => s.Reason == SkipReason.InUse) == true));
    }

    private void ShowProgress(RunProgress progress)
    {
        if (IsRunning && progress.Total > 0)
        {
            _progress = progress;
            Show();
        }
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
        ProgressPercent = _progress is { } p && IsRunning ? (int)(100L * p.Done / p.Total) : 0;
        ProgressText = IsRunning && Status != LinkStatus.Working ? Progress : null;
        string?[] notices = [_storeNotice, .. Backups.Select(b => b.LateNotice)];
        Notice = notices.Any(n => n is not null) ? string.Join("\n\n", notices.Where(n => n is not null)) : null;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        RaiseCanExecuteChanged();
    }

    private void RaiseCanExecuteChanged()
    {
        _update.RaiseCanExecuteChanged();
        foreach (var line in Backups)
        {
            line.RaiseCanExecuteChanged();
        }
    }

    internal DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, _time.LocalTimeZone);

    internal static string Format(string text, params object[] values) =>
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
