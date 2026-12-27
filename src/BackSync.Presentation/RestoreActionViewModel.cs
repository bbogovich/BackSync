using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A file that was not put back, and why.</summary>
/// <param name="why">When it is to be told in other words than for a restore.</param>
public sealed class LeftRow(NotRestored left, string? why = null)
{
    public string Path { get; } = left.Path.Replace('/', '\\');

    public string Why { get; } = why ?? WhyOf(left.Reason);

    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement => $"{Path}. {Why}";

    internal static string WhyOf(RestoreReason reason) => reason switch
    {
        RestoreReason.Damaged => Texts.LeftDamaged,
        RestoreReason.NotInCopy => Texts.LeftNotInCopy,
        RestoreReason.InUse => Texts.LeftInUse,
        RestoreReason.NoRoom => Texts.LeftNoRoom,
        RestoreReason.TooLarge => Texts.LeftTooLarge,
        RestoreReason.NameNotAllowed => Texts.LeftName,
        RestoreReason.TooLong => Texts.LeftTooLong,
        RestoreReason.SameName => Texts.LeftSameName,
        RestoreReason.LeadsElsewhere => Texts.LeftLeadsElsewhere,
        RestoreReason.InTheWay => Texts.LeftInTheWay,
        RestoreReason.OnlineOnly => Texts.LeftOnlineOnly,
        RestoreReason.ChangedSince => Texts.LeftChangedSince,
        RestoreReason.InBackup => Texts.LeftInBackup,
        RestoreReason.Failed => Texts.LeftFailed,
        _ => throw new ArgumentOutOfRangeException(nameof(reason)),
    };
}

/// <summary>
/// Putting files back, one restore after the other, with what came of the last one and "Undo" (SCR-REST-01.E5, S6). It
/// belongs to the app and not to the page: a restore goes on when the page is left, and can still be undone after that.
/// </summary>
/// <remarks>Use it on the thread of the user interface.</remarks>
public sealed class RestoreActionViewModel : INotifyPropertyChanged, IDisposable
{
    // So often is the progress shown.
    private const int Between = 200;

    private readonly IFileRestorer _files;
    private readonly RelayCommand _undo;
    private readonly RelayCommand _stop;
    private CancellationTokenSource? _cancel;
    private List<RestoreResult> _done = [];
    private Task _work = Task.CompletedTask;
    private long _shown;

    public RestoreActionViewModel(IFileRestorer files)
    {
        _files = files;
        _undo = new RelayCommand(() => _ = UndoAsync(), () => !IsWorking && _done.Count > 0);
        _stop = new RelayCommand(Stop, () => IsWorking && _cancel?.IsCancellationRequested == false);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>For the log.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Files may have changed: whatever lists them looks again.</summary>
    internal event Action? Ended;

    public bool IsWorking { get; private set; }

    /// <summary>How far it is, otherwise null.</summary>
    public string? Progress { get; private set; }

    /// <summary>What was done, otherwise null.</summary>
    public string? Result { get; private set; }

    /// <summary>Why it ended early or left files as they are, otherwise null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The files that were not put back.</summary>
    public IReadOnlyList<LeftRow> Left { get; private set; } = [];

    public bool HasLeft => Left.Count > 0;

    public bool CanUndo => _undo.CanExecute(null);

    public ICommand UndoCommand => _undo;

    public ICommand StopCommand => _stop;

    /// <summary>The last restore, until it is done.</summary>
    public Task Working { get; private set; } = Task.CompletedTask;

    /// <summary>Ends it after the file that it is at; what was done until then stays.</summary>
    public void Stop()
    {
        _cancel?.Cancel();
        Show();
    }

    /// <summary>For when the app closes: ends it, and waits this long for the file that it is at.</summary>
    public void StopAndWait(TimeSpan limit)
    {
        _cancel?.Cancel();
        try
        {
            _work.Wait(limit);
        }
        catch (AggregateException)
        {
            // it was told to whoever listens
        }
    }

    public void Dispose() => _cancel?.Dispose();

    /// <param name="act">Not done on the thread of the user interface. Its results can come one by one.</param>
    internal void Start(Func<Action<RestoreProgress>, CancellationToken, IEnumerable<RestoreResult>> act)
    {
        if (!IsWorking)
        {
            Working = RunAsync(act, null);
        }
    }

    private Task UndoAsync()
    {
        var done = _done;
        return Working = RunAsync((_, stop) => Enumerable.Reverse(done).Select(d => _files.Undo(d, stop)), done);
    }

    /// <param name="undone">What is undone; null when files are put back.</param>
    private async Task RunAsync(
        Func<Action<RestoreProgress>, CancellationToken, IEnumerable<RestoreResult>> act, List<RestoreResult>? undone)
    {
        var context = SynchronizationContext.Current;
        using var cancel = _cancel = new CancellationTokenSource();
        (IsWorking, Progress, Result, Problem, Left) = (true, Texts.RestoreStarting, null, null, []);
        Show();
        List<RestoreResult> results = [];
        IReadOnlyList<string> also = [];
        var failed = false;
        try
        {
            await (_work = Task.Run(() =>
            {
                foreach (var result in act(Report, cancel.Token))
                {
                    results.Add(result);
                }

                also = [.. results.Where(r => r.Restored.Count > 0).Select(r => r.Folder).Distinct().SelectMany(_files.AlsoIn).Distinct()];
            }));
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            failed = true; // told below, with what was done before it
        }

        (IsWorking, Progress, _cancel) = (false, null, null);
        _done = undone is null ? [.. results.Where(r => r.Restored.Count > 0)] : StillDone(undone, results);
        Left = [.. results.SelectMany(r => r.Left).Select(l => new LeftRow(l))];
        Result = undone is null ? TextOf(results, also) : UndoneText(results);
        Problem = ProblemOf(results, failed, undone is not null);
        Show();
        Ended?.Invoke();

        void Report(RestoreProgress progress)
        {
            if (Environment.TickCount64 - _shown < Between)
            {
                return;
            }

            _shown = Environment.TickCount64;
            context.Do(() =>
            {
                if (IsWorking)
                {
                    Progress = Texts.Format(Texts.RestoreProgress, progress.Done + 1, progress.Count);
                    Show();
                }
            });
        }
    }

    /// <summary>What can still be undone, because undoing left it or did not come to it.</summary>
    private static List<RestoreResult> StillDone(List<RestoreResult> undone, List<RestoreResult> results)
    {
        List<RestoreResult> still = [];
        for (var i = 0; i < undone.Count; i++)
        {
            // The last one was undone first.
            var result = results.ElementAtOrDefault(undone.Count - 1 - i);
            var finished = result?.Restored.Select(r => r.Target).ToHashSet() ?? [];
            var left = result?.Left.Select(l => l.Path).ToHashSet() ?? [];
            var rest = undone[i].Restored
                .Where(r => result?.Outcome == RestoreOutcome.Done ? left.Contains(r.Target) : !finished.Contains(r.Target)).ToList();
            if (rest.Count > 0)
            {
                still.Add(undone[i] with { Restored = rest });
            }
        }

        return still;
    }

    private static string? TextOf(List<RestoreResult> results, IReadOnlyList<string> also)
    {
        var count = results.Sum(r => r.Restored.Count);
        var replaced = results.Sum(r => r.Restored.Count(f => f.Aside is not null));
        var there = results.Sum(r => r.AlreadyThere);
        var other = results.FirstOrDefault(r => r.Folder.PlaceId is null)?.Folder.Folder;
        string?[] parts =
        [
            count == 0 ? (there == 0 ? Texts.RestoreNoneBack : null)
                : other is null ? Counted(count, Texts.RestoreBackOne, Texts.RestoreBackMany)
                : Texts.Format(count == 1 ? Texts.RestoreElsewhereOne : Texts.RestoreElsewhereMany, count, other),
            Counted(replaced, Texts.RestoreReplacedOne, Texts.RestoreReplacedMany),
            Counted(there, Texts.RestoreThereOne, Texts.RestoreThereMany),
            also.Count == 0 ? null : Texts.Format(Texts.RestoreAlsoIn, string.Join(", ", also)),
            .. results.SelectMany(r => r.MayAsk).Distinct().Select(name => Texts.Format(Texts.RestoreMayAsk, name)),
        ];
        return Joined(parts);
    }

    private static string? UndoneText(List<RestoreResult> results) =>
        Counted(results.Sum(r => r.Restored.Count), Texts.RestoreUndoneOne, Texts.RestoreUndoneMany) ?? Texts.RestoreNoneUndone;

    private static string? ProblemOf(List<RestoreResult> results, bool failed, bool isUndo)
    {
        var left = results.Sum(r => r.Left.Count);
        var ended = results.FirstOrDefault(r => r.Outcome != RestoreOutcome.Done);
        return Joined(
        [
            left == 0 ? null
                : left == 1 ? (isUndo ? Texts.RestoreNotUndoneOne : Texts.RestoreLeftOne)
                : Texts.Format(isUndo ? Texts.RestoreNotUndoneMany : Texts.RestoreLeftMany, left),
            ended?.Outcome switch
            {
                RestoreOutcome.Stopped => Texts.RestoreEndedStopped.With(ended.Folder.Folder),
                RestoreOutcome.SourceAway => Texts.RestoreEndedSourceAway.With(ended.Folder.Folder),
                RestoreOutcome.TargetAway => Texts.RestoreEndedTargetAway.With(ended.Folder.Folder),
                RestoreOutcome.NoRoom => Texts.RestoreEndedNoRoom.With(ended.Folder.Folder, SizeText.Of(ended.MissingBytes)),
                RestoreOutcome.TargetRefused => Texts.RestoreEndedRefused.With(ended.Folder.Folder),
                RestoreOutcome.DriveLetGo => Texts.RestoreEndedLetGo.With(ended.Folder.Folder),
                _ => failed ? Texts.RestoreEndedFailed.With() : null,
            },
        ]);
    }

    private static string? Counted(int count, string one, string many) => count switch
    {
        0 => null,
        1 => one,
        _ => Texts.Format(many, count),
    };

    private static string? Joined(IEnumerable<string?> parts)
    {
        var text = string.Join(' ', parts.Where(p => p is not null));
        return text.Length == 0 ? null : text;
    }

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _undo.RaiseCanExecuteChanged();
        _stop.RaiseCanExecuteChanged();
    }
}
