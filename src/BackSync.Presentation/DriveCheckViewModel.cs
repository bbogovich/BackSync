using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A copy that is damaged or missing, where it is and what is wrong with it (R-HLT-003.C3).</summary>
public sealed class DamagedRow
{
    internal DamagedRow(DamagedCopy copy, TimeProvider time)
    {
        File = copy.Path.Length == 0 ? Texts.CheckWholeFolder : copy.Path.Replace('/', '\\');
        Where = copy.TakenUtc is { } taken
            ? Texts.Format(Texts.CheckInCheckpoint, TimeZoneInfo.ConvertTimeFromUtc(taken, time.LocalTimeZone), copy.Task)
            : Texts.Format(Texts.CheckInBackup, copy.Task);
        Why = WhyOf(copy.Reason);
    }

    public string File { get; }

    public string Where { get; }

    public string Why { get; }

    /// <summary>The row as one text, for screen readers.</summary>
    public string Announcement => Texts.Format(Texts.CheckRow, File, Where, Why);

    internal static string WhyOf(DamageReason reason) => reason switch
    {
        DamageReason.Missing => Texts.DamageMissing,
        DamageReason.Unreadable => Texts.DamageUnreadable,
        DamageReason.Different => Texts.DamageDifferent,
        DamageReason.DiffersFromOriginal => Texts.DamageDiffers,
        DamageReason.FolderMissing => Texts.DamageFolder,
        DamageReason.ListUnreadable => Texts.DamageList,
        _ => throw new ArgumentOutOfRangeException(nameof(reason)),
    };
}

/// <summary>
/// The check of one drive or network place: its button, how far it is, and what it found (SCR-PLACE-01.E4,
/// SCR-HIST-01.E4). There is one for each as long as the app runs, so a check goes on when the page is left.
/// </summary>
/// <remarks>Use it on the thread of the user interface.</remarks>
public sealed class DriveCheckViewModel : INotifyPropertyChanged
{
    // So often is the progress shown.
    private const int Between = 200;

    private readonly DriveChecksViewModel _owner;
    private readonly RelayCommand _check;
    private readonly RelayCommand _copy;
    private CheckTarget _target;
    private CancellationTokenSource? _cancel;
    private Task _work = Task.CompletedTask;
    private bool _wasWaiting;
    private long _shown;

    internal DriveCheckViewModel(DriveChecksViewModel owner, CheckTarget target)
    {
        (_owner, _target) = (owner, target);
        _check = new RelayCommand(CheckOrStop, () => _cancel?.IsCancellationRequested != true);
        _copy = new RelayCommand(() => Working = CopyAsync(), () => CanCopy);
        Apply(target);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id => _target.Id;

    /// <summary>"Check this drive", "Go on" after a check that was stopped, or "Stop" (C4).</summary>
    public string ButtonText => IsWorking ? Texts.CheckStop
        : _target.State.StartedUtc is not null ? Texts.CheckGoOn
        : _target.IsNetwork ? Texts.CheckPlace : Texts.CheckDrive;

    /// <summary>The button with the name of the drive, for screen readers.</summary>
    public string ButtonName => Texts.Format(Texts.CheckButtonOf, ButtonText, _target.Name);

    public ICommand CheckCommand => _check;

    public bool IsWorking => _cancel is not null;

    /// <summary>When everything was last read (C2). A check that was stopped in between has two dates.</summary>
    public string LastText { get; private set; } = "";

    /// <summary>How far a check is that was stopped, otherwise null.</summary>
    public string? Begun { get; private set; }

    public string? Progress { get; private set; }

    /// <summary>Why it ended early, otherwise null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Whether a check found something, or read everything.</summary>
    public bool HasResult => _target.State.Last is not null || Damaged.Count > 0;

    public string ResultTitle { get; private set; } = "";

    public string ResultText { get; private set; } = "";

    public IReadOnlyList<DamagedRow> Damaged { get; private set; } = [];

    public bool HasDamaged => Damaged.Count > 0;

    /// <summary>Where the list is, for the card of the drive, which has only the count.</summary>
    public string? SeeHistory => HasDamaged ? Texts.CheckSeeHistory : null;

    /// <summary>That files of a checkpoint are only named (C5), otherwise null.</summary>
    public string? OnlyNamed { get; private set; }

    /// <summary>"Copy them again" (C5).</summary>
    public ICommand CopyCommand => _copy;

    /// <summary>Whether there is something that the button can do; it is not shown otherwise.</summary>
    public bool HasCopy => _target.Damaged.Any(d => d.MayBeCopied);

    public bool CanCopy => HasCopy && !IsWorking;

    public string CopyName => Texts.Format(Texts.CheckButtonOf, Texts.CheckCopy, _target.Name);

    /// <summary>What was copied again, otherwise null.</summary>
    public string? Copied { get; private set; }

    /// <summary>The files that were not copied again.</summary>
    public IReadOnlyList<LeftRow> Left { get; private set; } = [];

    public bool HasLeft => Left.Count > 0;

    /// <summary>What was begun last, until it is done.</summary>
    public Task Working { get; private set; } = Task.CompletedTask;

    /// <summary>When the last check ended; what was found by one that is not complete is the latest.</summary>
    internal DateTime ResultUtc => _target.State.StartedUtc ?? _target.State.Last?.EndedUtc ?? default;

    internal void Apply(CheckTarget target)
    {
        _target = target;
        var (state, last) = (target.State, target.State.Last);
        LastText = LastOf(last);
        Begun = state.StartedUtc is { } begun
            ? Texts.Format(Texts.CheckBegun, Local(begun), state.Files + state.Unjudged, state.TotalFiles) : null;
        Damaged = [.. target.Damaged.Select(d => new DamagedRow(d, _owner.Time))];
        OnlyNamed = target.Damaged.Any(d => d.TakenUtc is not null) ? Texts.CheckOnlyNamed : null;

        // The findings are those of the check that began last, also when it is not complete.
        if (state.StartedUtc is not null && HasDamaged)
        {
            ResultTitle = Texts.Format(Texts.CheckTitleBegun, target.Name);
            ResultText = Joined(DamagedText(state.Files), Unjudged(state.Unjudged));
        }
        else if (last is not null)
        {
            var (from, to) = (Local(last.StartedUtc), Local(last.EndedUtc));
            ResultTitle = IsOneDay(from, to)
                ? Texts.Format(Texts.CheckTitle, target.Name, to) : Texts.Format(Texts.CheckTitleSpan, target.Name, from, to);
            ResultText = Joined(
                HasDamaged ? DamagedText(last.Files)
                    : last.Damaged > 0 ? Texts.Format(Texts.CheckRepaired, last.Files)
                    : last.Files > 0 ? Counted(last.Files, Texts.CheckFineOne, Texts.CheckFineMany)
                    : last.Unjudged > 0 ? null : Texts.CheckNothing,
                Unjudged(last.Unjudged));
        }

        Show();
    }

    internal void Stop() => _cancel?.Cancel();

    internal void Wait(TimeSpan limit)
    {
        try
        {
            _work.Wait(limit);
        }
        catch (AggregateException)
        {
            // it was told to whoever listens
        }
    }

    private void CheckOrStop()
    {
        if (IsWorking)
        {
            Stop();
            Show();
        }
        else
        {
            Working = CheckAsync();
        }
    }

    private Task CheckAsync() => WorkAsync(async (context, stop) =>
    {
        var outcome = await Run(() => _owner.Checker.Check(Id, p => Report(context, p.IsWaiting, () => p.IsWaiting ? Texts.CheckWaiting
            : Texts.Format(Texts.CheckProgress, p.Files, p.TotalFiles, SizeText.Of(p.Bytes), SizeText.Of(p.TotalBytes))), stop));
        Problem = outcome switch
        {
            CheckOutcome.Away => Texts.CheckEndedAway,
            CheckOutcome.LetGo => Texts.CheckEndedLetGo,
            _ => null,
        } is { } early ? early.With(_target.Name) : null;
    }, Texts.CheckEndedFailed);

    private Task CopyAsync() => WorkAsync(async (context, stop) =>
    {
        var result = await Run(() => _owner.Checker.CopyAgain(
            Id, p => Report(context, false, () => Texts.Format(Texts.CheckCopying, p.Done + 1, p.Count)), stop));
        Left = [.. result.Left.Select(l => new LeftRow(l, WhyLeft(l.Reason)))];
        Copied = Joined(
            Counted(result.Copied, Texts.CheckCopiedOne, Texts.CheckCopiedMany)
                ?? (HasLeft || result.Outcome != CheckOutcome.Complete ? Texts.CheckCopiedNone : Texts.CheckCopiedRight),
            Counted(Left.Count, Texts.CheckLeftOne, Texts.CheckLeftMany));
        Problem = result.Outcome switch
        {
            CheckOutcome.Away => Texts.CheckCopyAway,
            CheckOutcome.LetGo => Texts.CheckCopyLetGo,
            _ => null,
        } is { } early ? early.With(_target.Name) : null;
    }, Texts.CheckCopyFailed);

    private async Task WorkAsync(Func<SynchronizationContext?, CancellationToken, Task> act, ProblemText failed)
    {
        using var cancel = new CancellationTokenSource();
        _cancel = cancel;
        (Progress, Problem, Copied, Left) = (Texts.CheckStarting, null, null, []);
        Show();
        try
        {
            await act(SynchronizationContext.Current, cancel.Token);
        }
        catch (Exception e)
        {
            _owner.Fail(e);
            Problem = failed.With(_target.Name);
        }

        (_cancel, Progress) = (null, null);
        Show();
        await _owner.RefreshAsync();
    }

    private Task<T> Run<T>(Func<T> act)
    {
        var work = Task.Run(act);
        _work = work;
        return work;
    }

    private void Report(SynchronizationContext? context, bool isWaiting, Func<string> text)
    {
        if (isWaiting == _wasWaiting && Environment.TickCount64 - _shown < Between)
        {
            return;
        }

        (_wasWaiting, _shown) = (isWaiting, Environment.TickCount64);
        var progress = text();
        context.Do(() =>
        {
            if (IsWorking)
            {
                Progress = progress;
                Show();
            }
        });
    }

    /// <summary>In other words than for a restore, where the copy is what is read.</summary>
    internal static string WhyLeft(RestoreReason reason) => reason switch
    {
        RestoreReason.NotInCopy => Texts.CheckLeftNoOriginal,
        RestoreReason.ChangedSince => Texts.CheckLeftChanged,
        RestoreReason.Damaged => Texts.CheckLeftOriginal,
        _ => LeftRow.WhyOf(reason),
    };

    private string LastOf(CheckDone? last)
    {
        if (last is null)
        {
            return Texts.CheckNever;
        }

        var (from, to) = (Local(last.StartedUtc), Local(last.EndedUtc));
        return !IsOneDay(from, to) ? Texts.Format(Texts.CheckLastSpan, from, to)
            : Texts.Format(to.Year == _owner.Time.GetLocalNow().Year ? Texts.CheckLast : Texts.CheckLastYear, to);
    }

    /// <summary>A check over midnight is told as one day.</summary>
    private static bool IsOneDay(DateTime from, DateTime to) => from.Date == to.Date || to - from < TimeSpan.FromDays(1);

    private DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, _owner.Time.LocalTimeZone);

    private string DamagedText(int files) => Damaged.Count == 1
        ? Texts.Format(Texts.CheckDamagedOne, files) : Texts.Format(Texts.CheckDamagedMany, files, Damaged.Count);

    private static string? Unjudged(int count) => Counted(count, Texts.CheckUnjudgedOne, Texts.CheckUnjudgedMany);

    private static string? Counted(int count, string one, string many) => count switch
    {
        0 => null,
        1 => one,
        _ => Texts.Format(many, count),
    };

    private static string Joined(params string?[] parts) => string.Join(' ', parts.Where(p => p is not null));

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _check.RaiseCanExecuteChanged();
        _copy.RaiseCanExecuteChanged();
    }
}
