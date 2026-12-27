namespace BackSync.Core;

/// <content>What became of the files since a checkpoint, and their old versions (R-RST-001). Nothing on a drive is changed.</content>
public sealed partial class StoredTask
{
    /// <summary>
    /// Compares a checkpoint with the original as it is now. It takes no turn, so that no run waits for it, and it ends
    /// when a drive that it reads is to be unplugged.
    /// </summary>
    /// <param name="listed">Told as soon as everything is known that size and time tell; the other files are read after that (C6).</param>
    /// <param name="read">Told the index and the result of each of these.</param>
    /// <returns>
    /// What is known in the end. Whatever went wrong, it lists the files of the checkpoint if its list could be read,
    /// because their old versions can be opened all the same.
    /// </returns>
    public CheckpointComparison Compare(
        TaskCheckpoint checkpoint, Action<CheckpointComparison>? listed, Action<int, FileSinceCheckpoint>? read,
        CancellationToken cancellationToken)
    {
        if (ListOf(checkpoint) is not { } contents)
        {
            return new CheckpointComparison(
                checkpoint, RootOf(checkpoint.LinkId) is null ? ComparisonState.CheckpointAway : ComparisonState.ListUnreadable, [], []);
        }

        var files = contents.Files.Select(f => new FileSinceCheckpoint(f, FileChange.Unknown)).ToArray();
        if (_places.Look(Task.SourceId).Path is not { } original)
        {
            return Now(ComparisonState.OriginalAway);
        }

        // Only the drive of the original: the list is all that is needed of the other one.
        using var job = _work.Begin(original);
        if (job is null)
        {
            return Now(ComparisonState.OriginalAway);
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.NoNewFile);
        return Now(_engine.Compare(
            original, files, () => listed?.Invoke(Now(ComparisonState.Complete)), i => read?.Invoke(i, files[i]), stop.Token));

        CheckpointComparison Now(ComparisonState state) => new(checkpoint, state, [.. files], contents.Skipped);
    }

    /// <summary>
    /// Copies the version that a checkpoint holds into the folder, as a read-only file of its own, so that no program
    /// works in the checkpoint (C5). Null when the drive is away or let go, or the checkpoint does not hold the file.
    /// </summary>
    public string? CopyOldVersion(TaskCheckpoint checkpoint, string path, string folder, CancellationToken cancellationToken)
    {
        if (RootOf(checkpoint.LinkId) is not { } root)
        {
            return null;
        }

        using var job = _work.Begin(root);
        if (job is null || _checkpoints.FolderWith(root, checkpoint.Checkpoint, path) is not { } from)
        {
            return null;
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
        return WaitingFiles.CopyTo(folder, from, path, stop.Token);
    }

    private CheckpointContents? ListOf(TaskCheckpoint checkpoint)
    {
        if (RootOf(checkpoint.LinkId) is not { } root)
        {
            return null;
        }

        try
        {
            using var job = _work.Begin(root);
            return job is null ? null : _checkpoints.Read(root, checkpoint.Checkpoint);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
