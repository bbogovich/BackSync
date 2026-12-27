using System.Diagnostics.CodeAnalysis;

namespace BackSync.Core;

public sealed partial class SyncEngine
{
    /// <summary>Brings both sides to the same state, compared with the one they last agreed on (R-SYN-001, R-SYN-002, R-SYN-003).</summary>
    /// <param name="rule">How files that are replaced or removed are set aside, on either side.</param>
    /// <param name="match">Until the first match is completed nothing is removed (R-SYN-002).</param>
    /// <param name="agreed">The large changes that the user has agreed to, if any (R-SAF-002.C6).</param>
    /// <param name="noNewFile">Ends the run as well, but the current file is finished first (R-PLC-004.C1).</param>
    /// <param name="putsOff">Asked with the size before each copy; true leaves the file for a later run (R-RUN-001.C6).</param>
    /// <param name="notes">Gets each file that was copied, replaced, removed or asked about, at once (R-HLT-002.C1).</param>
    /// <remarks>
    /// It can end after any step: the baseline follows each step, and the next run plans from what it finds. What
    /// cannot be done is part of the result; an error of the store ends the run.
    /// </remarks>
    [SuppressMessage("Design", "CA1068", Justification = "Only the runs that nobody asked for need the last one.")]
    public RunResult RunSync(
        string rootA, string rootB, IStore store, Guid linkId, SetAsideRule rule, SyncMatch match,
        IReadOnlyList<LargeChange>? agreed, IProgress<RunProgress>? progress, CancellationToken cancellationToken, CancellationToken noNewFile = default,
        Func<long, bool>? putsOff = null, HistoryRun? notes = null)
    {
        notes ??= HistoryRun.None;
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, noNewFile);
        LargeChangeCheck? large = null;
        RunMeter? meter = null;
        int copied = 0, replaced = 0, removed = 0;
        List<SkippedPath> skipped = [];
        List<SyncQuestion> questions = [];
        var asked = new FileQuestions(store, linkId, match.NameOfB, _time.GetUtcNow().UtcDateTime, notes);
        try
        {
            var (a, b) = ScanBoth(linkId, rootA, rootB, stopping.Token);
            if (!b.IsPresent)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []);
            }

            var baseline = store.GetBaseline(linkId);
            MatchRules? first = null;
            List<ComparedFile> compared = [];
            if (!match.IsDone || !baseline.Contains(Completed))
            {
                if (match.IsDone)
                {
                    match.SetDone(false); // the baseline was lost, or the places are others now (R-SYN-002.C9)
                }

                compared = CompareContents(rootA, rootB, a, b, match.Answer?.Shown.Compared, progress, stopping.Token);
                first = new MatchRules(compared, match.NameOfB, match.Answer);
                rule = rule.ForFirstMatch();
            }

            StopIfGone(rootA, rootB);
            var plan = SyncPlanner.Plan(a, b, first is null ? baseline : [], LargestOn(rootA), LargestOn(rootB), first, asked);
            if (first is null)
            {
                large = new LargeChangeCheck(store, linkId, _time);
                large.Look(baseline, plan.Skipped, PlannedChanges.Of(plan, Side.A, a), PlannedChanges.Of(plan, Side.B, b));
                if (!large.MayGoAhead(agreed))
                {
                    return new RunResult(RunOutcome.Held, 0, 0, []) { Large = large.Large };
                }
            }
            else
            {
                if (match.Answer is null && HoldsFiles(a) && HoldsFiles(b))
                {
                    return new RunResult(RunOutcome.Held, 0, 0, []) { Comparison = Comparison(plan, compared) };
                }

                // What a match that was cut off has saved must not lead to a removal later.
                store.RemoveFromBaseline(linkId, baseline.Select(e => e.Path));
            }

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
                var needs = RoomFor(plan.Steps.SelectMany(s => CopiesTo(side, s)), rule);
                if (room.RoomOn(RootOf(side))?.MissingFor(needs) is > 0 and var missing)
                {
                    return new RunResult(RunOutcome.Failed, 0, 0, []) { MissingBytes = missing };
                }
            }

            asked.Look(plan);
            skipped.AddRange(plan.Skipped);
            questions.AddRange(plan.Questions);
            if (plan.Agreed.Count > 0)
            {
                store.SaveBaseline(linkId, plan.Agreed);
            }

            meter = new RunMeter(progress, plan.Steps.Count(IsOnFile), plan.Steps.Sum(BytesOf));

            // An answer about a folder takes several steps. When one that makes way fails, the rest make no sense.
            var failed = new HashSet<string>();
            foreach (var step in plan.Steps)
            {
                stopping.Token.ThrowIfCancellationRequested();
                if (step.Answers is { } question && failed.Contains(question))
                {
                    continue;
                }

                if (step.Kind == StepKind.RemoveFolder && skipped.Any(s => IsBelow(s.Path, step.Path)))
                {
                    continue; // what is left in it has been reported
                }

                if (step.Kind is StepKind.RemoveFile or StepKind.RemoveFolder)
                {
                    StopIfGone(rootA, rootB);
                }

                if (IsOnFile(step))
                {
                    meter.Begin(step.Path);
                }

                if (Do(step) is { } reason)
                {
                    StopIfGone(rootA, rootB);
                    skipped.Add(new SkippedPath(step.Path, reason));
                    if (step is { Answers: not null, Kind: StepKind.RemoveFile or StepKind.RemoveFolder or StepKind.CreateFolder })
                    {
                        failed.Add(step.Answers);
                    }
                }

                if (IsOnFile(step))
                {
                    meter.End(BytesOf(step));
                }
            }

            // What was left as it is does not matter: it is not in the baseline, so it is never taken for deleted.
            if (first is not null)
            {
                store.SaveBaseline(linkId, [Completed]);
                match.SetDone(true);
            }

            large?.End();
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
            FileAct? act = null;
            try
            {
                if (!IsAsScanned(rootA, step.A, step.TargetPath) || !IsAsScanned(rootB, step.B, step.TargetPath))
                {
                    return SkipReason.ChangedSince;
                }

                switch (step.Kind)
                {
                    case StepKind.CreateFolder:
                        mover.CreateFolder(target, step.TargetPath);
                        agreed = SyncPlanner.FolderEntry(step.Path);
                        break;

                    case StepKind.Compare:
                        var hash = mover.Hash(rootA, step.A!.Path, cancellationToken);
                        if (hash != mover.Hash(rootB, step.B!.Path, cancellationToken))
                        {
                            questions.Add(new SyncQuestion(QuestionKind.TwoVersions, step.Path, step.A, step.B));
                            asked.Ask(questions[^1]);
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

                        if (putsOff?.Invoke(step.New!.Size) == true)
                        {
                            return SkipReason.SavesPower;
                        }

                        agreed = CopyTo(step, meter!.Copied);
                        act = step.Old is null ? FileAct.Copied : FileAct.Replaced;
                        break;

                    case StepKind.KeepBoth:
                        if (KeepSecond(step) is { } reason)
                        {
                            return reason;
                        }

                        agreed = CopyTo(step, meter!.Copied);
                        act = step.Old is null ? FileAct.Copied : FileAct.Replaced;
                        break;

                    case StepKind.RemoveFile:
                        mover.RemoveFile(target, step.TargetPath, RuleFor(step));
                        removed++;
                        act = FileAct.Removed;
                        break;

                    case StepKind.RemoveFolder:
                        mover.RemoveFolder(target, step.TargetPath);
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

            Save(store, linkId, step.Path, agreed, notes, act, step.Target);

            if (step.Answers is null || step.Settles)
            {
                asked.Close(step.Path);
            }

            large?.Count(step.Target == Side.A ? Side.B : Side.A, step.Path);
            return null;
        }

        // The version that was not chosen can be brought back, also when the task keeps nothing (R-SAF-001.C4).
        SetAsideRule RuleFor(SyncStep step) => step.Answers is null ? rule : rule.AtLeastThirtyDays();

        BaselineEntry CopyTo(SyncStep step, Action<long> report)
        {
            var (from, to) = step.Target == Side.A ? (rootB, rootA) : (rootA, rootB);
            var copy = mover.CopyFile(from, to, step.Path, step.Old is null ? null : RuleFor(step), cancellationToken, step.TargetPath, report);
            _ = step.Old is null ? copied++ : replaced++;
            return EntryOf(step.Target, step.Path, copy);
        }

        // Side B's version gets its new name on both sides before anything takes its place.
        SkipReason? KeepSecond(SyncStep step)
        {
            var (fileA, fileB) = (step.A!, step.B!);
            var (nameOnA, nameOnB) = (Paths.Beside(fileA.Path, step.NewName!), Paths.Beside(fileB.Path, step.NewName!));
            if (room.RoomOn(rootA)?.MissingFor(fileB.Size) > 0 || room.RoomOn(rootB)?.MissingFor(fileA.Size + fileB.Size) > 0)
            {
                return SkipReason.NoRoom;
            }

            if (putsOff?.Invoke(Math.Max(fileA.Size, fileB.Size)) == true)
            {
                return SkipReason.SavesPower;
            }

            var onA = mover.CopyFile(rootB, rootA, fileB.Path, null, cancellationToken, nameOnA);
            copied++;
            notes.Add(new HistoryItem(nameOnA, FileAct.Copied, Side.A));
            var onB = mover.CopyFile(rootB, rootB, fileB.Path, null, cancellationToken, nameOnB);
            copied++;
            notes.Add(new HistoryItem(nameOnB, FileAct.Copied, Side.B));
            if (onA.Hash != onB.Hash || !IsAsScanned(rootB, fileB, fileB.Path))
            {
                return SkipReason.ChangedSince;
            }

            store.SaveBaseline(
                linkId, [new BaselineEntry(nameOnA, false, onA.Size, onA.CopyModifiedUtc, onB.Size, onB.CopyModifiedUtc, onA.Hash)]);
            return null;
        }
    }

    /// <summary>What the baseline of a link holds, besides its paths, once the first match is completed.</summary>
    private static BaselineEntry Completed { get; } = SyncPlanner.FolderEntry("");

    private static bool HoldsFiles(ScanResult side) => side.Skipped.Count > 0 || side.Entries.Any(e => !e.IsFolder);

    private static MatchComparison Comparison(SyncPlan plan, IReadOnlyList<ComparedFile> compared)
    {
        return new([.. plan.Agreed.Where(e => !e.IsFolder)], To(Side.B), To(Side.A), plan.Questions, plan.Skipped, compared);

        FileEntry[] To(Side side) => [.. plan.Steps.Where(s => s.Kind == StepKind.Copy && s.Target == side).Select(s => s.New!)];
    }

    /// <summary>The sizes of what the step copies to a side, and of what is there in its place.</summary>
    private static (long Size, long OldSize)[] CopiesTo(Side side, SyncStep step) => step.Kind switch
    {
        StepKind.Copy when step.Target == side => [(step.New!.Size, step.Answers is null ? step.Old?.Size ?? 0 : 0)],
        StepKind.KeepBoth when side == Side.A => [(step.B!.Size, 0)],
        StepKind.KeepBoth => [(step.B!.Size, 0), (step.A!.Size, step.Answers is null ? step.B.Size : 0)],
        _ => [],
    };

    private static bool IsOnFile(SyncStep step) => step.Kind is not (StepKind.CreateFolder or StepKind.RemoveFolder);

    private static long BytesOf(SyncStep step) => step.Kind is StepKind.Copy or StepKind.KeepBoth ? step.New?.Size ?? 0 : 0;

    private static bool IsBelow(string path, string folder) => Paths.Above(path).Contains(folder, PathNames.Comparer);
}
