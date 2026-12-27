namespace BackSync.Core;

/// <summary>A finished checkpoint of a task, with the destination that holds it.</summary>
/// <param name="Folder">What to call the destination, as <see cref="PlaceRegistry.Describe"/> does.</param>
/// <param name="Path">The full path of its folder now.</param>
public sealed record TaskCheckpoint(Guid LinkId, string Folder, string Path, Checkpoint Checkpoint);

/// <content>The checkpoints of a task (A-CHK-1).</content>
public sealed partial class StoredTask
{
    private readonly ICheckpoints _checkpoints;

    /// <summary>The finished checkpoints on the drives that are there, the newest first. It looks for the folders, which can take long.</summary>
    public IReadOnlyList<TaskCheckpoint> Checkpoints()
    {
        var found = new List<TaskCheckpoint>();
        foreach (var link in Task.Links)
        {
            if (_places.Look(link.DestinationId).Path is not { } root)
            {
                continue;
            }

            try
            {
                found.AddRange(_checkpoints.List(root, Id)
                    .Select(c => new TaskCheckpoint(link.Id, NameOf(link), Paths.Full(root, c.Folder), c)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // The drive has just gone away.
            }
        }

        return [.. found.OrderByDescending(c => c.Checkpoint.TakenUtc)];
    }

    /// <summary>The destinations that are away, so that <see cref="Checkpoints"/> cannot tell what is on them.</summary>
    public IReadOnlyList<string> PlacesAway() =>
        [.. Task.Links.Where(l => _places.Look(l.DestinationId).Path is null).Select(NameOf)];

    /// <summary>
    /// Deletes a checkpoint, after the user has agreed to it. It waits for a run on the same drive. Null when the drive
    /// is away or let go; then nothing was changed.
    /// </summary>
    public CheckpointRemoval? DeleteCheckpoint(TaskCheckpoint checkpoint, CancellationToken cancellationToken)
    {
        using var request = _scheduler.Ask(Id, [checkpoint.LinkId]);
        using var turn = request.Take(checkpoint.LinkId, cancellationToken);
        if (RootOf(checkpoint.LinkId) is not { } root)
        {
            return null;
        }

        using var job = _work.Begin(root);
        return job is null ? null : _checkpoints.Delete(root, checkpoint.Checkpoint, job.NoNewFile);
    }

    /// <summary>
    /// Deletes what is left of checkpoints that were cut off, on the drives that are there (R-CHK-001.C6). Called when a
    /// drive comes back, and from time to time. It does nothing while a run of this task is in progress.
    /// </summary>
    public void RemoveUnfinished(CancellationToken cancellationToken)
    {
        if (Task is not { Purpose: TaskPurpose.Checkpoint } task)
        {
            return;
        }

        foreach (var link in task.Links)
        {
            try
            {
                if (IsRunning() || RootOf(link.Id) is not { } before || !_checkpoints.HasUnfinished(before, Id))
                {
                    continue;
                }

                using var request = _scheduler.Ask(Id, [link.Id]);
                using var turn = request.Take(link.Id, cancellationToken);
                if (RootOf(link.Id) is not { } root)
                {
                    continue;
                }

                using var job = _work.Begin(root);
                if (job is not null)
                {
                    using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.NoNewFile);
                    _checkpoints.RemoveUnfinished(root, Id, stop.Token);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                // The drive went away or is let go meanwhile; it is tried again when it is back.
            }
        }

        bool IsRunning()
        {
            lock (_recording)
            {
                return _runningLink is not null;
            }
        }
    }

    /// <summary>
    /// Nobody is reminded of a checkpoint that is saved only on request (DLG-SETUP-03.S1). For others the time follows
    /// from how often they are saved.
    /// </summary>
    private static int? RemindDaysOf(SyncTask task, Link link) =>
        task.Purpose != TaskPurpose.Checkpoint ? link.RemindDays
            : task.Repeat is { } repeat ? CheckpointSchedule.RemindDays(repeat) : null;

    /// <summary>A checkpoint that lacks files is a finished one as well, and no later run adds them (R-CHK-001.C7).</summary>
    private DateTime? LastSuccessOf(SyncTask task, Link link) =>
        task.Purpose == TaskPurpose.Checkpoint ? _store.GetLastFinishedRun(link.Id)?.EndedUtc : link.LastSuccessUtc;

    private string? RootOf(Guid linkId) =>
        Task.Links.FirstOrDefault(l => l.Id == linkId) is { } link ? _places.Look(link.DestinationId).Path : null;
}
