namespace BackSync.Core;

/// <content>Finds the checkpoints that are due (R-CHK-002). All of it is to be called with _lock.</content>
/// <remarks>
/// Whether one is due is worked out anew at each look, from the last runs and the clock. So nothing has to be kept while
/// its drive is away or a pause lasts, and it is found again when the drive is back, also after a restart. The finder of
/// changes has no part in it: a changed file never starts a full copy.
/// </remarks>
public sealed partial class Scheduler
{
    // A timer stands still while the computer sleeps and does not notice that the clock is set.
    private static readonly TimeSpan ToLookAgain = TimeSpan.FromHours(1);

    // When a checkpoint was last started by itself. It holds back one of which no run is recorded.
    private readonly Dictionary<Guid, DateTimeOffset> _tried = []; // by link
    private DateTimeOffset? _lookForCheckpoints;

    /// <summary>Adds the checkpoints that can be saved now to what is due, and takes out those that no longer are.</summary>
    private void FindCheckpoints(IReadOnlyList<SyncTask> tasks, bool isPaused)
    {
        _lookForCheckpoints = null;
        foreach (var task in tasks.Where(t => RepeatOf(t) is not null))
        {
            foreach (var link in task.Links.Select(l => l.Id))
            {
                var due = isPaused || task.Paused ? DateTimeOffset.MaxValue : DueOf(task, link);
                if (due != DateTimeOffset.MaxValue)
                {
                    var next = due > Now && due < Now + ToLookAgain ? due : Now + ToLookAgain;
                    _lookForCheckpoints = _lookForCheckpoints < next ? _lookForCheckpoints : next;
                }

                if (due > Now)
                {
                    _due.Remove(link); // saved or changed meanwhile
                }
                else if (!_due.ContainsKey(link) && !_putOff.ContainsKey(link) && _running.All(t => t.LinkId != link)
                    && !WasJustTried(link) && IsReady(task, link))
                {
                    _due[link] = new Due(Now + ToSettle, isRetry: false);
                }
            }
        }
    }

    private static RepeatEvery? RepeatOf(SyncTask task) =>
        task is { Purpose: TaskPurpose.Checkpoint, Mode: TaskMode.Automatic } ? task.Repeat : null;

    private DateTimeOffset DueOf(SyncTask task, Guid link) => new(
        CheckpointSchedule.DueUtc(
            RepeatOf(task)!.Value, _store.GetLastFinishedRun(link), _store.GetLastRun(link), Now.UtcDateTime, _time.LocalTimeZone),
        TimeSpan.Zero);

    private bool WasJustTried(Guid link) =>
        _tried.TryGetValue(link, out var tried) && tried <= Now && Now < tried + ToLookAgain;
}
