namespace BackSync.Core;

/// <summary>What happens to a large change that waits, other than going ahead with it (R-SAF-002).</summary>
public sealed partial class SyncEngine
{
    /// <summary>
    /// Looks whether the large change of a held backup is still there (C8), and changes nothing: a run may have started
    /// meanwhile, so what was found is for the caller to store. Null when it cannot be told, because a folder is away.
    /// </summary>
    public LargeChangeLook? LookAtBackup(
        string originalRoot, string backupRoot, IStore store, Guid linkId, CancellationToken cancellationToken)
    {
        if (ScanBoth(originalRoot, backupRoot, cancellationToken) is not var (original, backup))
        {
            return null;
        }

        var baseline = store.GetBaseline(linkId);
        var plan = BackupPlanner.Plan(original, backup, largest: LargestOn(backupRoot), baseline: baseline);
        return Look(store, linkId, baseline, plan.Skipped, PlannedChanges.Of(plan, original, baseline));
    }

    /// <summary>The same for two folders that are kept the same. Null as well while they have to be matched first.</summary>
    public LargeChangeLook? LookAtSync(string rootA, string rootB, IStore store, Guid linkId, CancellationToken cancellationToken)
    {
        var baseline = store.GetBaseline(linkId);
        if (!baseline.Contains(Completed) || ScanBoth(rootA, rootB, cancellationToken) is not var (a, b))
        {
            return null;
        }

        var asked = new FileQuestions(store, linkId, "", _time.GetUtcNow().UtcDateTime, HistoryRun.None);
        var plan = SyncPlanner.Plan(a, b, baseline, LargestOn(rootA), LargestOn(rootB), null, asked);
        return Look(store, linkId, baseline, plan.Skipped, PlannedChanges.Of(plan, Side.A, a), PlannedChanges.Of(plan, Side.B, b));
    }

    private LargeChangeLook Look(
        IStore store, Guid linkId, IReadOnlyList<BaselineEntry> baseline, IReadOnlyList<SkippedPath> skipped,
        params IReadOnlyList<PlannedChanges> sides)
    {
        var check = new LargeChangeCheck(store, linkId, scanner.LeaveOut, _time);
        check.Look(baseline, skipped, sides);
        return new LargeChangeLook(check.Large, check.Waiting);
    }

    private (ScanResult A, ScanResult B)? ScanBoth(string rootA, string rootB, CancellationToken cancellationToken)
    {
        var a = scanner.Scan(rootA, cancellationToken);
        var b = a.IsPresent ? scanner.Scan(rootB, cancellationToken) : ScanResult.Absent;
        return b.IsPresent && scanner.IsPresent(rootA) && scanner.IsPresent(rootB) ? (a, b) : null;
    }

    /// <summary>
    /// Copies the files concerned back to the side where they are gone or changed (C7). What is there is set aside; what
    /// changed after the question is left. For a backup it is the only thing that writes to the original.
    /// </summary>
    /// <param name="noNewFile">Ends it as well, but the current file is finished first (R-PLC-004.C1).</param>
    /// <remarks>
    /// It can end after any file: what was not put back is still held by the next run. The result counts the files put
    /// back as copied.
    /// </remarks>
    public RunResult PutBack(
        string rootA, string rootB, IStore store, Guid linkId, SetAsideRule rule, LargeChange change, HistoryRun notes,
        CancellationToken cancellationToken, CancellationToken noNewFile = default)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, noNewFile);
        var (from, to) = change.Arose == Side.A ? (rootB, rootA) : (rootA, rootB);
        rule = rule.AtLeastThirtyDays();
        var copied = 0;
        List<SkippedPath> skipped = [];
        List<string> created = [];
        try
        {
            var now = scanner.Scan(to, stopping.Token);
            if (!now.IsPresent || !scanner.IsPresent(from))
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []);
            }

            var present = new Dictionary<string, FileEntry>(PathNames.Comparer);
            foreach (var entry in now.Entries)
            {
                present.TryAdd(entry.Path, entry);
            }

            foreach (var folder in change.Folders.OrderBy(f => f.Path, PathNames.Comparer))
            {
                stopping.Token.ThrowIfCancellationRequested();
                Report(folder.Path, () => CreateFolders([folder.Path, .. Paths.Above(folder.Path)]));
            }

            foreach (var file in change.Files)
            {
                stopping.Token.ThrowIfCancellationRequested();
                Report(file.Path, () => CreateFolders(Paths.Above(file.Old.Path)) ?? Restore(file));
            }

            // Last, because every file in a folder changes its time.
            var times = change.Folders.ToDictionary(f => f.Path, f => f.ModifiedUtc, PathNames.Comparer);
            foreach (var folder in created.Where(times.ContainsKey).OrderDescending(PathNames.Comparer))
            {
                stopping.Token.ThrowIfCancellationRequested();
                try
                {
                    mover.SetModified(to, folder, true, times[folder]);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    StopIfGone(rootA, rootB); // otherwise nothing is lost
                }
            }

            store.ForgetRecentChanges(linkId);

            void Report(string path, Func<SkipReason?> act)
            {
                SkipReason? reason;
                try
                {
                    reason = act();
                }
                catch (FileInUseException)
                {
                    reason = SkipReason.InUse;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    reason = SkipReason.CopyFailed;
                }

                if (reason is { } why)
                {
                    StopIfGone(rootA, rootB);
                    skipped.Add(new SkippedPath(path, why));
                }
            }

            // From the outermost on; the paths come with the innermost first.
            SkipReason? CreateFolders(IEnumerable<string> paths)
            {
                foreach (var path in paths.Reverse())
                {
                    if (present.TryGetValue(path, out var known))
                    {
                        if (!known.IsFolder)
                        {
                            return SkipReason.FileAndFolder;
                        }

                        continue;
                    }

                    var spelled = Paths.SpelledIn(present, path);
                    mover.CreateFolder(to, spelled);
                    created.Add(spelled);
                    present[path] = new FileEntry(spelled, true, 0, default);
                }

                return null;
            }

            SkipReason? Restore(ChangedFile file)
            {
                var target = file.New?.Path ?? Paths.SpelledIn(present, file.Old.Path);
                if (!IsAsScanned(from, file.Old, file.Old.Path))
                {
                    return SkipReason.ChangedSince;
                }

                var current = scanner.Find(to, target);
                if (current is { IsFolder: true })
                {
                    return SkipReason.FileAndFolder;
                }

                if (current is not null && SyncPlanner.IsSame(current, file.Old.Size, file.Old.ModifiedUtc))
                {
                    return null; // it is back already
                }

                if (current is not null && !IsAsScanned(to, file.New, target))
                {
                    return SkipReason.ChangedSince;
                }

                if (room.RoomOn(to)?.MissingFor(file.Old.Size) > 0)
                {
                    return SkipReason.NoRoom;
                }

                var copy = mover.CopyFile(from, to, file.Old.Path, current is null ? null : rule, cancellationToken, target);
                copied++;
                var act = current is null ? FileAct.Copied : FileAct.Replaced;
                Save(store, linkId, file.Path, EntryOf(change.Arose, file.Path, copy), notes, act, change.Arose);
                return null;
            }
        }
        catch (OperationCanceledException)
        {
            return new RunResult(RunOutcome.Stopped, copied, 0, skipped);
        }

        return new RunResult(skipped.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips, copied, 0, skipped);
    }
}
