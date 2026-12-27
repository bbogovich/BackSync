namespace BackSync.Core;

/// <content>
/// What a run would do, for the user to see before it (R-RUN-003), and the part of a run that finds it out. Both come
/// here for their plan, so that they cannot differ; nothing in this file writes to a place or the store.
/// </content>
public sealed partial class SyncEngine
{
    /// <param name="Changes">Null unless it is the first run.</param>
    /// <param name="Large">Null when it is; it has looked, and remembered nothing.</param>
    private sealed record BackupLook(BackupPlan Plan, HeldChanges? Changes, LargeChangeCheck? Large);

    /// <param name="Rule">As it applies to this run: the first match keeps what it replaces for longer.</param>
    /// <param name="Comparison">What the user has to decide on first; null when there is nothing or it was decided.</param>
    /// <param name="Large">Null for the first match; it has looked, and remembered nothing.</param>
    private sealed record SyncLook(SyncPlan Plan, SetAsideRule Rule, MatchComparison? Comparison, LargeChangeCheck? Large);

    /// <summary>What <see cref="RunBackup"/> would do now. It writes nothing, and reads files only for the first run.</summary>
    /// <param name="progress">Gets the files that are read for the first run.</param>
    /// <remarks>An error of the store or of a scan is thrown, as in a run.</remarks>
    public RunPreview PreviewBackup(
        string originalRoot, string backupRoot, IStore store, Guid linkId, SetAsideRule rule, FirstMatch? first,
        IReadOnlyList<LargeChange>? agreed, IProgress<RunProgress>? progress, CancellationToken cancellationToken) =>
        Preview(originalRoot, backupRoot, (original, backup) =>
        {
            var look = Look(originalRoot, backupRoot, original, backup, store, linkId, first, progress, cancellationToken);
            if (look.Changes?.IsCoveredBy(first?.Agreed) == false)
            {
                return new RunPreview(PreviewState.Asks) { First = look.Changes };
            }

            return look.Large?.IsAgreed(agreed) == false
                ? new RunPreview(PreviewState.Asks) { Large = look.Large.Large }
                : new RunPreview(PreviewState.Known)
                {
                    Steps = [.. InOrder(look.Plan).Select(StepOf)],
                    Skipped = look.Plan.Skipped,
                    Room = RoomOn(Side.B, backupRoot, RoomFor(look.Plan, rule), backup.Leftovers),
                };
        }, cancellationToken);

    /// <summary>What <see cref="RunSync"/> would do now. It writes nothing, and reads files only for the first match.</summary>
    /// <param name="progress">Gets the files that are read for the first match.</param>
    /// <remarks>An error of the store or of a scan is thrown, as in a run.</remarks>
    public RunPreview PreviewSync(
        string rootA, string rootB, IStore store, Guid linkId, SetAsideRule rule, SyncMatch match,
        IReadOnlyList<LargeChange>? agreed, IProgress<RunProgress>? progress, CancellationToken cancellationToken) =>
        Preview(rootA, rootB, (a, b) =>
        {
            var baseline = store.GetBaseline(linkId);
            var asked = new FileQuestions(store, linkId, match.NameOfB, _time.GetUtcNow().UtcDateTime, HistoryRun.None);
            var look = Look(
                rootA, rootB, a, b, store, linkId, rule, match, NeedsMatch(match, baseline), baseline, asked, progress, cancellationToken);
            if (look.Comparison is not null)
            {
                return new RunPreview(PreviewState.Asks) { Match = look.Comparison };
            }

            if (look.Large?.IsAgreed(agreed) == false)
            {
                return new RunPreview(PreviewState.Asks) { Large = look.Large.Large };
            }

            var holdsSkipped = look.Plan.Skipped.SelectMany(s => Paths.Above(s.Path)).ToHashSet(PathNames.Comparer);
            return new RunPreview(PreviewState.Known)
            {
                // The run leaves a folder that still holds something it skipped.
                Steps = [.. look.Plan.Steps.Where(s => s.Kind != StepKind.RemoveFolder || !holdsSkipped.Contains(s.Path)).SelectMany(StepsOf)],
                Skipped = look.Plan.Skipped,
                Questions = look.Plan.Questions,
                Room =
                [
                    .. RoomOn(Side.A, rootA, RoomFor(look.Plan, Side.A, look.Rule), a.Leftovers),
                    .. RoomOn(Side.B, rootB, RoomFor(look.Plan, Side.B, look.Rule), b.Leftovers),
                ],
            };
        }, cancellationToken);

    private RunPreview Preview(
        string rootA, string rootB, Func<ScanResult, ScanResult, RunPreview> look, CancellationToken cancellationToken)
    {
        try
        {
            var a = scanner.Scan(rootA, cancellationToken);
            var b = a.IsPresent ? scanner.Scan(rootB, cancellationToken) : ScanResult.Absent;
            cancellationToken.ThrowIfCancellationRequested();
            return b.IsPresent ? look(a, b) : new RunPreview(PreviewState.Away);
        }
        catch (OperationCanceledException)
        {
            return new RunPreview(cancellationToken.IsCancellationRequested ? PreviewState.Stopped : PreviewState.Away);
        }
    }

    /// <summary>Plans a backup from what the scans found, and looks what the user has to be asked before it.</summary>
    private BackupLook Look(
        string originalRoot, string backupRoot, ScanResult original, ScanResult backup, IStore store, Guid linkId, FirstMatch? first,
        IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        var compared = first is null
            ? [] : CompareContents(originalRoot, backupRoot, original, backup, first.Agreed?.Compared, progress, cancellationToken);
        StopIfGone(originalRoot, backupRoot);
        var equal = compared.Where(c => c.Hash is not null).Select(c => c.Original.Path).ToHashSet();
        var baseline = store.GetBaseline(linkId);
        var plan = BackupPlanner.Plan(original, backup, equal, LargestOn(backupRoot), baseline);
        if (first is not null)
        {
            return new BackupLook(
                plan,
                new HeldChanges(
                    [.. plan.Actions.Where(a => a.Kind == ActionKind.Replace).Select(a => a.Backup!)],
                    [.. plan.Actions.Where(a => a.Kind == ActionKind.RemoveFile).Select(a => a.Backup!)],
                    compared),
                null);
        }

        var large = new LargeChangeCheck(store, linkId, scanner.LeaveOut, _time);
        large.Look(baseline, plan.Skipped, PlannedChanges.Of(plan, original, baseline));
        return new BackupLook(plan, null, large);
    }

    /// <summary>Whether the two folders have to be matched, for the first time or again because the baseline was lost (R-SYN-002.C9).</summary>
    private static bool NeedsMatch(SyncMatch match, IReadOnlyList<BaselineEntry> baseline) => !match.IsDone || !baseline.Contains(Completed);

    /// <summary>The same as for a backup, for two folders that are kept the same.</summary>
    /// <param name="isFirst">What <see cref="NeedsMatch"/> says.</param>
    private SyncLook Look(
        string rootA, string rootB, ScanResult a, ScanResult b, IStore store, Guid linkId, SetAsideRule rule, SyncMatch match, bool isFirst,
        IReadOnlyList<BaselineEntry> baseline, FileQuestions asked, IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        MatchRules? first = null;
        List<ComparedFile> compared = [];
        if (isFirst)
        {
            compared = CompareContents(rootA, rootB, a, b, match.Answer?.Shown.Compared, progress, cancellationToken);
            first = new MatchRules(compared, match.NameOfB, match.Answer);
            rule = rule.ForFirstMatch();
        }

        StopIfGone(rootA, rootB);
        var plan = SyncPlanner.Plan(a, b, first is null ? baseline : [], LargestOn(rootA), LargestOn(rootB), first, asked);
        if (first is not null)
        {
            var asks = match.Answer is null && HoldsFiles(a) && HoldsFiles(b);
            return new SyncLook(plan, rule, asks ? Comparison(plan, compared) : null, null);
        }

        var large = new LargeChangeCheck(store, linkId, scanner.LeaveOut, _time);
        large.Look(baseline, plan.Skipped, PlannedChanges.Of(plan, Side.A, a), PlannedChanges.Of(plan, Side.B, b));
        return new SyncLook(plan, rule, null, large);
    }

    /// <summary>The times first, as the run does.</summary>
    private static IEnumerable<PlanAction> InOrder(BackupPlan plan) =>
        plan.Actions.Where(a => a.Kind == ActionKind.SetTime).Concat(plan.Actions.Where(a => a.Kind != ActionKind.SetTime));

    private static long RoomFor(BackupPlan plan, SetAsideRule rule) => RoomFor(
        plan.Actions.Where(a => a.Kind is ActionKind.Copy or ActionKind.Replace).Select(a => (a.Size, a.OldSize)), rule);

    private static long RoomFor(SyncPlan plan, Side side, SetAsideRule rule) => RoomFor(plan.Steps.SelectMany(s => CopiesTo(side, s)), rule);

    /// <param name="leftovers">What copies that were cut off have left behind; a run deletes them before it needs the room.</param>
    private PreviewRoom[] RoomOn(Side side, string root, long needed, IReadOnlyList<string> leftovers)
    {
        if (needed == 0)
        {
            return [];
        }

        var missing = room.RoomOn(root)?.MissingFor(needed) ?? 0;
        return [new PreviewRoom(side, needed, missing <= 0 ? 0 : Math.Max(0, missing - leftovers.Sum(l => scanner.Find(root, l)?.Size ?? 0)))];
    }

    private static PreviewStep StepOf(PlanAction action) => action.Kind switch
    {
        ActionKind.CreateFolder => new(PreviewAct.CreateFolder, action.Target, Side.B, 0),
        ActionKind.Copy => new(PreviewAct.Copy, action.Target, Side.B, action.Size),
        ActionKind.Replace => new(PreviewAct.Replace, action.Target, Side.B, action.Size),
        ActionKind.SetTime => new(PreviewAct.SetTime, action.Target, Side.B, action.Size),
        ActionKind.RemoveFile => new(PreviewAct.RemoveFile, action.Backup!.Path, Side.B, action.OldSize),
        _ => new(PreviewAct.RemoveFolder, action.Backup!.Path, Side.B, 0),
    };

    /// <summary>To keep both versions takes three copies.</summary>
    private static IEnumerable<PreviewStep> StepsOf(SyncStep step) => step.Kind switch
    {
        StepKind.CreateFolder => [new(PreviewAct.CreateFolder, step.TargetPath, step.Target, 0)],
        StepKind.Copy => [CopyOf(step)],
        StepKind.KeepBoth =>
        [
            new(PreviewAct.Copy, Paths.Beside(step.A!.Path, step.NewName!), Side.A, step.B!.Size),
            new(PreviewAct.Copy, Paths.Beside(step.B.Path, step.NewName!), Side.B, step.B.Size),
            CopyOf(step),
        ],
        StepKind.Compare => [new(PreviewAct.Compare, step.B!.Path, step.Target, step.B.Size)],
        StepKind.RemoveFile => [new(PreviewAct.RemoveFile, step.TargetPath, step.Target, step.Old!.Size)],
        _ => [new(PreviewAct.RemoveFolder, step.TargetPath, step.Target, 0)],
    };

    private static PreviewStep CopyOf(SyncStep step) =>
        new(step.Old is null ? PreviewAct.Copy : PreviewAct.Replace, step.TargetPath, step.Target, step.New!.Size);
}
