namespace BackSync.Core;

/// <summary>How a run ended (M-RUN-1.F4).</summary>
public enum RunOutcome
{
    Complete,
    CompleteWithSkips,
    Stopped,

    /// <summary>One of the two places could not be used; nothing was copied.</summary>
    Failed,

    /// <summary>A place is away, so no run was started and none is recorded (R-PLC-001.V1).</summary>
    NotStarted,
}

/// <summary>What a run did.</summary>
public sealed record RunResult(RunOutcome Outcome, int Copied, int Replaced, IReadOnlyList<SkippedPath> Skipped)
{
    /// <summary>The folders that are away; only when the run was not started.</summary>
    public IReadOnlyList<string> Away { get; init; } = [];
}

/// <summary>Files done of the files to do.</summary>
public readonly record struct RunProgress(int Done, int Total);

/// <summary>Scans, plans and copies (A-CORE-1).</summary>
public sealed class SyncEngine(IScanner scanner, IFileMover mover)
{
    /// <summary>Brings the backup up to date with the original, which is only read.</summary>
    /// <remarks>Files that cannot be copied are part of the result. Stopping discards an unfinished copy.</remarks>
    public RunResult RunBackup(
        string originalRoot, string backupRoot, IProgress<RunProgress>? progress, CancellationToken cancellationToken)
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

            var plan = BackupPlanner.Plan(original, backup);
            skipped.AddRange(plan.Skipped);
            var total = plan.Actions.Count(a => a.Kind != ActionKind.CreateFolder);
            var done = 0;
            progress?.Report(new RunProgress(0, total));

            foreach (var action in plan.Actions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (action.Kind == ActionKind.CreateFolder)
                {
                    if (!TryDo(() => mover.CreateFolder(backupRoot, action.Path)))
                    {
                        skipped.Add(new SkippedPath(action.Path, SkipReason.CopyFailed));
                    }

                    continue;
                }

                var replace = action.Kind == ActionKind.Replace;
                if (!TryDo(() => mover.CopyFile(originalRoot, backupRoot, action.Path, replace, cancellationToken)))
                {
                    skipped.Add(new SkippedPath(action.Path, SkipReason.CopyFailed));
                }
                else if (replace)
                {
                    replaced++;
                }
                else
                {
                    copied++;
                }

                progress?.Report(new RunProgress(++done, total));
            }
        }
        catch (OperationCanceledException)
        {
            return new RunResult(RunOutcome.Stopped, copied, replaced, skipped);
        }

        return new RunResult(
            skipped.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips, copied, replaced, skipped);
    }

    private static bool TryDo(Action change)
    {
        try
        {
            change();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
