namespace BackSync.Core;

/// <summary>How a run ended (M-RUN-1.F4).</summary>
public enum RunOutcome
{
    Complete,

    /// <summary>The run reached its end, but left files as they are: skipped, or in question.</summary>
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
    /// <summary>How many files were removed; only a two-way sync removes any.</summary>
    public int Removed { get; init; }

    /// <summary>The files that the user must decide about; they were left as they are on both sides.</summary>
    public IReadOnlyList<SyncQuestion> Questions { get; init; } = [];

    /// <summary>The folders that are away; only when the run was not started.</summary>
    public IReadOnlyList<string> Away { get; init; } = [];

    /// <summary>How much room the backup, or one side of a two-way sync, lacks; only when the run failed because of that.</summary>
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
            if (room.RoomOn(backupRoot)?.MissingFor(RoomFor(plan.Actions.Select(a => (a.Size, a.OldSize)), rule)) is > 0 and var missing)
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

    /// <summary>Brings both sides to the same state, compared with the one they last agreed on (R-SYN-001, R-SYN-003).</summary>
    /// <param name="rule">How files that are replaced or removed are set aside, on either side.</param>
    /// <remarks>
    /// It can end after any step: the baseline follows each step, and the next run plans from what it finds. What
    /// cannot be done is part of the result; an error of the store ends the run.
    /// </remarks>
    public RunResult RunSync(
        string rootA, string rootB, IStore store, Guid linkId, SetAsideRule rule,
        IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        int copied = 0, replaced = 0, removed = 0;
        List<SkippedPath> skipped = [];
        List<SyncQuestion> questions = [];
        try
        {
            var a = scanner.Scan(rootA, cancellationToken);
            var b = a.IsPresent ? scanner.Scan(rootB, cancellationToken) : ScanResult.Absent;
            if (!b.IsPresent)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []);
            }

            var plan = SyncPlanner.Plan(a, b, store.GetBaseline(linkId));

            // Before the leftovers are deleted: they are the only sign that a missing file was not deleted by anyone.
            if (plan.Forgotten.Count > 0)
            {
                store.RemoveFromBaseline(linkId, plan.Forgotten);
            }

            foreach (var (root, scan) in new[] { (rootA, a), (rootB, b) })
            {
                foreach (var leftover in scan.Leftovers)
                {
                    mover.DeleteLeftover(root, leftover);
                }
            }

            foreach (var side in new[] { Side.A, Side.B })
            {
                var copies = plan.Steps.Where(s => s.Kind == StepKind.Copy && s.Target == side);
                var needs = RoomFor(copies.Select(s => (s.New!.Size, s.Old?.Size ?? 0)), rule);
                if (room.RoomOn(RootOf(side))?.MissingFor(needs) is > 0 and var missing)
                {
                    return new RunResult(RunOutcome.Failed, 0, 0, []) { MissingBytes = missing };
                }
            }

            skipped.AddRange(plan.Skipped);
            questions.AddRange(plan.Questions);
            if (plan.Agreed.Count > 0)
            {
                store.SaveBaseline(linkId, plan.Agreed);
            }

            var total = plan.Steps.Count(IsOnFile);
            var done = 0;
            progress?.Report(new RunProgress(0, total));

            foreach (var step in plan.Steps)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (step.Kind == StepKind.RemoveFolder && skipped.Any(s => IsBelow(s.Path, step.Path)))
                {
                    continue; // what is left in it has been reported
                }

                if (Do(step) is { } reason)
                {
                    skipped.Add(new SkippedPath(step.Path, reason));
                }

                if (IsOnFile(step))
                {
                    progress?.Report(new RunProgress(++done, total));
                }
            }
        }
        catch (OperationCanceledException)
        {
            return Result(RunOutcome.Stopped);
        }

        return Result(skipped.Count + questions.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips);

        RunResult Result(RunOutcome outcome) =>
            new(outcome, copied, replaced, skipped) { Removed = removed, Questions = questions };

        string RootOf(Side side) => side == Side.A ? rootA : rootB;

        SkipReason? Do(SyncStep step)
        {
            var target = RootOf(step.Target);
            BaselineEntry? agreed = null;
            try
            {
                if (!IsAsScanned(rootA, step.A, step.Path) || !IsAsScanned(rootB, step.B, step.Path))
                {
                    return SkipReason.ChangedSince;
                }

                switch (step.Kind)
                {
                    case StepKind.CreateFolder:
                        mover.CreateFolder(target, step.Path);
                        agreed = SyncPlanner.FolderEntry(step.Path);
                        break;

                    case StepKind.Compare:
                        var hash = mover.Hash(rootA, step.A!.Path, cancellationToken);
                        if (hash != mover.Hash(rootB, step.B!.Path, cancellationToken))
                        {
                            questions.Add(new SyncQuestion(QuestionKind.TwoVersions, step.Path, step.A, step.B));
                            return null;
                        }

                        agreed = new BaselineEntry(
                            step.Path, false, step.A.Size, step.A.ModifiedUtc, step.B.Size, step.B.ModifiedUtc, hash);
                        break;

                    case StepKind.Copy:
                        // Asked again for each file: others use the drive too.
                        if (room.RoomOn(target)?.MissingFor(step.New!.Size) > 0)
                        {
                            return SkipReason.NoRoom;
                        }

                        var from = RootOf(step.Target == Side.A ? Side.B : Side.A);
                        var copy = mover.CopyFile(from, target, step.Path, step.Old is null ? null : rule, cancellationToken);
                        agreed = step.Target == Side.B
                            ? new(step.Path, false, copy.Size, copy.OriginalModifiedUtc, copy.Size, copy.CopyModifiedUtc, copy.Hash)
                            : new(step.Path, false, copy.Size, copy.CopyModifiedUtc, copy.Size, copy.OriginalModifiedUtc, copy.Hash);
                        _ = step.Old is null ? copied++ : replaced++;
                        break;

                    case StepKind.RemoveFile:
                        mover.RemoveFile(target, step.Path, rule);
                        removed++;
                        break;

                    case StepKind.RemoveFolder:
                        mover.RemoveFolder(target, step.Path);
                        break;
                }
            }
            catch (FileInUseException)
            {
                return SkipReason.InUse;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return step.Kind is StepKind.RemoveFile or StepKind.RemoveFolder ? SkipReason.RemoveFailed : SkipReason.CopyFailed;
            }

            if (agreed is null)
            {
                store.RemoveFromBaseline(linkId, [step.Path]);
            }
            else
            {
                store.SaveBaseline(linkId, [agreed]);
            }

            return null;
        }
    }

    private static bool IsOnFile(SyncStep step) => step.Kind is not (StepKind.CreateFolder or StepKind.RemoveFolder);

    private static bool IsBelow(string path, string folder) =>
        path.Length > folder.Length && path[folder.Length] == '/' && path.StartsWith(folder, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the scan would find the same now (R-SYN-003.C1). A file that is only online now cannot be read without fetching it.</summary>
    private bool IsAsScanned(string root, FileEntry? scanned, string path)
    {
        var now = scanner.Find(root, scanned?.Path ?? path);
        if (now is null || scanned is null)
        {
            return now is null && scanned is null;
        }

        return now.IsFolder == scanned.IsFolder
            && (now.IsFolder || (now.Size == scanned.Size && now.ModifiedUtc == scanned.ModifiedUtc))
            && (now.Attributes & ~scanned.Attributes & (FolderScanner.OnlineOnly | FileAttributes.ReparsePoint)) == 0;
    }

    /// <summary>
    /// The most room the copies take at any moment. An earlier version still counts while its new one is written, and
    /// afterwards too if it is set aside.
    /// </summary>
    private static long RoomFor(IEnumerable<(long Size, long OldSize)> copies, SetAsideRule rule)
    {
        long taken = 0, most = 0;
        foreach (var (size, oldSize) in copies)
        {
            taken += size;
            most = Math.Max(most, taken);
            taken -= rule.KeepDays > 0 ? 0 : oldSize;
        }

        return most;
    }
}
