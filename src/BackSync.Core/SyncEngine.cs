namespace BackSync.Core;

/// <summary>How a run ended (M-RUN-1.F4).</summary>
public enum RunOutcome
{
    Complete,
    CompleteWithSkips,
    Stopped,

    /// <summary>One of the two places could not be used, or the backup has too little room; nothing was copied.</summary>
    Failed,

    /// <summary>A place is away, so no run was started and none is recorded (R-PLC-001.V1).</summary>
    NotStarted,
}

/// <summary>What a run did.</summary>
public sealed record RunResult(RunOutcome Outcome, int Copied, int Replaced, IReadOnlyList<SkippedPath> Skipped)
{
    /// <summary>The folders that are away; only when the run was not started.</summary>
    public IReadOnlyList<string> Away { get; init; } = [];

    /// <summary>How much room the backup lacks; only when the run failed because of that.</summary>
    public long MissingBytes { get; init; }

    /// <summary>The files set aside that would make up for it, for the user to decide; empty when they would not.</summary>
    public IReadOnlyList<SetAsideFile> Offer { get; init; } = [];
}

/// <summary>Files done of the files to do.</summary>
public readonly record struct RunProgress(int Done, int Total);

/// <summary>Scans, plans and copies (A-CORE-1).</summary>
public sealed class SyncEngine(IScanner scanner, IFileMover mover, IDriveRoom room)
{
    /// <summary>Brings the backup up to date with the original, which is only read.</summary>
    /// <param name="rule">How files that are replaced are set aside.</param>
    /// <param name="agreed">Called after each copy with what both sides hold now.</param>
    /// <remarks>Files that cannot be copied are part of the result. Stopping discards an unfinished copy.</remarks>
    public RunResult RunBackup(
        string originalRoot, string backupRoot, SetAsideRule rule, Action<BaselineEntry>? agreed,
        IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        int copied = 0, replaced = 0;
        List<SkippedPath> skipped = [];
        try
        {
            var original = scanner.Scan(originalRoot, cancellationToken);
            if (!original.IsPresent)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []);
            }

            var backup = scanner.Scan(backupRoot, cancellationToken);
            if (!backup.IsPresent)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []);
            }

            foreach (var leftover in backup.Leftovers)
            {
                mover.DeleteLeftover(backupRoot, leftover);
            }

            var plan = BackupPlanner.Plan(original, backup);
            if (room.RoomOn(backupRoot)?.MissingFor(RoomFor(plan, rule)) is > 0 and var missing)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []) { MissingBytes = missing };
            }

            skipped.AddRange(plan.Skipped);
            var total = plan.Actions.Count(a => a.Kind != ActionKind.CreateFolder);
            var done = 0;
            progress?.Report(new RunProgress(0, total));

            foreach (var action in plan.Actions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Do(action) is { } reason)
                {
                    skipped.Add(new SkippedPath(action.Path, reason));
                }
                else if (action.Kind == ActionKind.Replace)
                {
                    replaced++;
                }
                else if (action.Kind == ActionKind.Copy)
                {
                    copied++;
                }

                if (action.Kind != ActionKind.CreateFolder)
                {
                    progress?.Report(new RunProgress(++done, total));
                }
            }
        }
        catch (OperationCanceledException)
        {
            return new RunResult(RunOutcome.Stopped, copied, replaced, skipped);
        }

        return new RunResult(
            skipped.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips, copied, replaced, skipped);

        SkipReason? Do(PlanAction action)
        {
            CopiedFile copy;
            try
            {
                if (action.Kind == ActionKind.CreateFolder)
                {
                    mover.CreateFolder(backupRoot, action.Path);
                    return null;
                }

                // Asked again for each file: others use the drive too, and files grow after they are listed.
                if (room.RoomOn(backupRoot)?.MissingFor(action.Size) > 0)
                {
                    return SkipReason.NoRoom;
                }

                copy = mover.CopyFile(
                    originalRoot, backupRoot, action.Path, action.Kind == ActionKind.Replace ? rule : null, cancellationToken);
            }
            catch (FileInUseException)
            {
                return SkipReason.InUse;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return SkipReason.CopyFailed;
            }

            agreed?.Invoke(new BaselineEntry(
                action.Path, false, copy.Size, copy.OriginalModifiedUtc, copy.Size, copy.CopyModifiedUtc, copy.Hash));
            return null;
        }
    }

    /// <summary>
    /// The most room the plan takes at any moment. An earlier version still counts while its new one is written, and
    /// afterwards too if it is set aside.
    /// </summary>
    private static long RoomFor(BackupPlan plan, SetAsideRule rule)
    {
        long taken = 0, most = 0;
        foreach (var action in plan.Actions)
        {
            taken += action.Size;
            most = Math.Max(most, taken);
            taken -= rule.KeepDays > 0 ? 0 : action.OldSize;
        }

        return most;
    }
}
