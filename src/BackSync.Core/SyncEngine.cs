using System.Diagnostics.CodeAnalysis;

namespace BackSync.Core;

/// <summary>How a run ended (M-RUN-1.F4).</summary>
public enum RunOutcome
{
    Complete,

    /// <summary>The run reached its end, but left files as they are: skipped, or in question.</summary>
    CompleteWithSkips,

    /// <summary>The user stopped it, BackSync was cut off, or one of the two places went away (R-PLC-003.C8).</summary>
    Stopped,

    /// <summary>One of the two places could not be used, or the backup has too little room; nothing was copied.</summary>
    Failed,

    /// <summary>A place is away, so no run was started and none is recorded (R-PLC-001.V1).</summary>
    NotStarted,

    /// <summary>The first run between folders that hold files waits for the user; nothing was changed (R-BAK-001.C7, R-SYN-002.C4).</summary>
    Held,
}

/// <summary>What a run did.</summary>
public sealed record RunResult(RunOutcome Outcome, int Copied, int Replaced, IReadOnlyList<SkippedPath> Skipped)
{
    /// <summary>How many files were removed from the backup, or from either side of a two-way sync.</summary>
    public int Removed { get; init; }

    /// <summary>The files that the user must decide about; they were left as they are on both sides.</summary>
    public IReadOnlyList<SyncQuestion> Questions { get; init; } = [];

    /// <summary>The folders that are away; only when the run was not started, or stopped because of that.</summary>
    public IReadOnlyList<AwayFolder> Away { get; init; } = [];

    /// <summary>How much room the backup, or one side of a two-way sync, lacks; only when the run failed because of that.</summary>
    public long MissingBytes { get; init; }

    /// <summary>The files set aside that would make up for it, for the user to decide; empty when they would not.</summary>
    public IReadOnlyList<SetAsideFile> Offer { get; init; } = [];

    /// <summary>What the user is asked about; only when the run is held.</summary>
    public HeldChanges? Held { get; init; }

    /// <summary>What is held because it is unusually large, for each side where it arose; only when the run is held for that (R-SAF-002).</summary>
    public IReadOnlyList<LargeChange> Large { get; init; } = [];

    /// <summary>What the first match of a two-way sync found; only when the run is held for the user's choice.</summary>
    public MatchComparison? Comparison { get; init; }
}

/// <summary>What the first run would do to files that the backup folder holds already.</summary>
/// <param name="Replaced">Files of the backup that differ from the original's.</param>
/// <param name="Removed">Files that only the backup has.</param>
/// <param name="Compared">Files that were read, so that they are not read again after the answer.</param>
public sealed record HeldChanges(
    IReadOnlyList<FileEntry> Replaced, IReadOnlyList<FileEntry> Removed, IReadOnlyList<ComparedFile> Compared)
{
    public int Count => Replaced.Count + Removed.Count;

    /// <summary>Whether the answer to <paramref name="asked"/> is about each of these files, as it is now.</summary>
    internal bool IsCoveredBy(HeldChanges? asked)
    {
        var known = (asked is null ? [] : asked.Replaced.Concat(asked.Removed)).ToDictionary(f => f.Path);
        return Replaced.Concat(Removed).All(f => known.GetValueOrDefault(f.Path)?.IsSameFile(f) == true);
    }
}

/// <summary>Two files of the same path and size but not the same time, on the two sides of a link.</summary>
/// <param name="Hash">The SHA-256 of both; null when the contents differ or could not be read.</param>
public sealed record ComparedFile(FileEntry Original, FileEntry Backup, string? Hash);

/// <summary>The first run of a link.</summary>
/// <param name="Agreed">The changes that the user has agreed to, if any.</param>
/// <param name="Matched">Called when no later run has to ask again.</param>
public sealed record FirstMatch(HeldChanges? Agreed, Action Matched);

/// <summary>Files done of the files to do, and the same in bytes to copy (R-RUN-002.C7).</summary>
/// <param name="File">The path that is worked on now; null between two of them.</param>
public readonly record struct RunProgress(int Done, int Total, long DoneBytes = 0, long TotalBytes = 0, string? File = null);

/// <summary>Scans, plans and copies (A-CORE-1).</summary>
public sealed partial class SyncEngine(IScanner scanner, IFileMover mover, IDriveRoom room, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    /// <summary>A run has scanned both sides of the link completely, and how long that took (R-SCN-002.C4).</summary>
    public event Action<Guid, TimeSpan>? Scanned;

    /// <summary>The largest file of the original when the drive of the backup cannot hold it, or null (R-CPY-003.C2).</summary>
    /// <remarks>It is asked when a backup is set up, so nothing is written, and neither folder has to be there.</remarks>
    public FileEntry? TooLargeFor(string originalRoot, string backupRoot, CancellationToken cancellationToken)
    {
        var limit = LargestOn(backupRoot);
        return limit == long.MaxValue
            ? null
            : scanner.Scan(originalRoot, cancellationToken).Entries.Where(e => e.Size > limit).MaxBy(e => e.Size);
    }

    /// <summary>Makes the backup equal to the original, which is only read (R-BAK-001).</summary>
    /// <param name="rule">How files that are replaced or removed are set aside.</param>
    /// <param name="first">For the first run between the two folders; null once they have been matched.</param>
    /// <param name="agreed">The large changes that the user has agreed to, if any (R-SAF-002.C6).</param>
    /// <param name="noNewFile">Ends the run as well, but the current file is finished first (R-PLC-004.C1).</param>
    /// <param name="putsOff">Asked with the size before each copy; true leaves the file for a later run (R-RUN-001.C6).</param>
    /// <param name="notes">Gets each file that was copied, replaced or removed, at once (R-HLT-002.C1).</param>
    /// <remarks>What cannot be done is part of the result; an error of the store ends the run. Stopping discards an unfinished copy.</remarks>
    [SuppressMessage("Design", "CA1068", Justification = "Only the runs that nobody asked for need the last one.")]
    public RunResult RunBackup(
        string originalRoot, string backupRoot, IStore store, Guid linkId, SetAsideRule rule, FirstMatch? first,
        IReadOnlyList<LargeChange>? agreed, IProgress<RunProgress>? progress, CancellationToken cancellationToken, CancellationToken noNewFile = default,
        Func<long, bool>? putsOff = null, HistoryRun? notes = null)
    {
        notes ??= HistoryRun.None;
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, noNewFile);
        LargeChangeCheck? large = null;
        RunMeter? meter = null;
        int copied = 0, replaced = 0, removed = 0;
        List<SkippedPath> skipped = [];
        try
        {
            var (original, backup) = ScanBoth(linkId, originalRoot, backupRoot, stopping.Token);
            if (!backup.IsPresent)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []);
            }

            var compared = first is null ? [] : CompareContents(originalRoot, backupRoot, original, backup, first.Agreed?.Compared, null, stopping.Token);
            StopIfGone(originalRoot, backupRoot);
            var equal = compared.Where(c => c.Hash is not null).ToDictionary(c => c.Original.Path, c => c.Hash);
            var baseline = store.GetBaseline(linkId);
            var plan = BackupPlanner.Plan(original, backup, equal.Keys.ToHashSet(), LargestOn(backupRoot), baseline);
            if (first is not null)
            {
                var changes = new HeldChanges(
                    [.. plan.Actions.Where(a => a.Kind == ActionKind.Replace).Select(a => a.Backup!)],
                    [.. plan.Actions.Where(a => a.Kind == ActionKind.RemoveFile).Select(a => a.Backup!)],
                    compared);
                if (!changes.IsCoveredBy(first.Agreed))
                {
                    return new RunResult(RunOutcome.Held, 0, 0, []) { Held = changes };
                }
            }
            else
            {
                large = new LargeChangeCheck(store, linkId, _time);
                large.Look(baseline, plan.Skipped, PlannedChanges.Of(plan, original, baseline));
                if (!large.MayGoAhead(agreed))
                {
                    return new RunResult(RunOutcome.Held, 0, 0, []) { Large = large.Large };
                }
            }

            foreach (var leftover in backup.Leftovers)
            {
                mover.DeleteLeftover(backupRoot, leftover);
            }

            var copies = plan.Actions.Where(a => a.Kind is ActionKind.Copy or ActionKind.Replace);
            if (room.RoomOn(backupRoot)?.MissingFor(RoomFor(copies.Select(a => (a.Size, a.OldSize)), rule)) is > 0 and var missing)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []) { MissingBytes = missing };
            }

            skipped.AddRange(plan.Skipped);
            meter = new RunMeter(progress, plan.Actions.Count(IsOnFile), plan.Actions.Sum(BytesOf));

            // What was not done, and the folders that therefore still hold something.
            var undone = new Dictionary<string, SkipReason>(PathNames.Comparer);
            var kept = new HashSet<string>(PathNames.Comparer);

            // An interrupted first run asks again until the files that are kept have their times. After that every
            // difference is BackSync's own doing, or newer than the answer.
            CarryOut(plan.Actions.Where(a => a.Kind == ActionKind.SetTime));
            if (first is not null)
            {
                store.SaveBaseline(linkId, BackupPlanner.Kept(original, backup, plan));
                first.Matched();
            }

            CarryOut(plan.Actions.Where(a => a.Kind != ActionKind.SetTime));

            // Last, because every change in a folder changes its time.
            foreach (var folder in plan.FolderTimes.Where(f => WhyUndone(f.Path) is null))
            {
                stopping.Token.ThrowIfCancellationRequested();
                try
                {
                    mover.SetModified(backupRoot, folder.Path, true, folder.ModifiedUtc);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    StopIfGone(originalRoot, backupRoot);

                    // Nothing is lost, and the next run tries again.
                }
            }

            large?.End();

            void CarryOut(IEnumerable<PlanAction> actions)
            {
                foreach (var action in actions)
                {
                    stopping.Token.ThrowIfCancellationRequested();
                    if (IsOnFile(action))
                    {
                        meter.Begin(action.Path);
                    }

                    if (Try(action) is { } reason && undone.TryAdd(action.Path, reason))
                    {
                        skipped.Add(new SkippedPath(action.Path, reason));
                        kept.UnionWith(Paths.Above(action.Path));
                    }

                    if (IsOnFile(action))
                    {
                        meter.End(BytesOf(action));
                    }
                }
            }

            SkipReason? Try(PlanAction action)
            {
                if (action.Kind == ActionKind.RemoveFolder && kept.Contains(action.Path))
                {
                    // What is left in it has been reported; a file of the original that needs its name has not.
                    return action.Original is null ? null : SkipReason.FileAndFolder;
                }

                if (WhyUndone(action.Path) is { } above)
                {
                    return above;
                }

                if (action.Kind is ActionKind.RemoveFile or ActionKind.RemoveFolder)
                {
                    StopIfGone(originalRoot, backupRoot);
                }

                var reason = Do(action);
                if (reason is not null)
                {
                    StopIfGone(originalRoot, backupRoot);
                }

                return reason;
            }

            // Nothing can be done below a folder that is not there.
            SkipReason? WhyUndone(string path) => undone.Count == 0
                ? null
                : Paths.Above(path).Prepend(path).Where(undone.ContainsKey).Select(p => (SkipReason?)undone[p]).FirstOrDefault();
        }
        catch (OperationCanceledException)
        {
            return Result(RunOutcome.Stopped);
        }

        return Result(skipped.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips);

        RunResult Result(RunOutcome outcome) => new(outcome, copied, replaced, skipped) { Removed = removed };

        SkipReason? Do(PlanAction action)
        {
            BaselineEntry? agreed = null;
            FileAct? act = null;
            try
            {
                if (!IsAsScanned(originalRoot, action.Original, action.Path) || !IsAsScanned(backupRoot, action.Backup, action.Target))
                {
                    return SkipReason.ChangedSince;
                }

                switch (action.Kind)
                {
                    case ActionKind.CreateFolder:
                        mover.CreateFolder(backupRoot, action.Target);
                        return null;

                    case ActionKind.RemoveFolder:
                        mover.RemoveFolder(backupRoot, action.Backup!.Path);
                        return null;

                    case ActionKind.RemoveFile:
                        mover.RemoveFile(backupRoot, action.Backup!.Path, rule);
                        removed++;
                        act = FileAct.Removed;
                        break;

                    case ActionKind.SetTime:
                        var (size, time) = (action.Size, action.Original!.ModifiedUtc);
                        agreed = new(action.Path, false, size, time, size, mover.SetModified(backupRoot, action.Backup!.Path, false, time));
                        break;

                    default:
                        // Asked again for each file: others use the drive too, and files grow after they are listed.
                        if (room.RoomOn(backupRoot)?.MissingFor(action.Size) > 0)
                        {
                            return SkipReason.NoRoom;
                        }

                        if (putsOff?.Invoke(action.Size) == true)
                        {
                            return SkipReason.SavesPower;
                        }

                        var copy = mover.CopyFile(
                            originalRoot, backupRoot, action.Path, action.Kind == ActionKind.Replace ? rule : null, cancellationToken,
                            action.Target, meter!.Copied);
                        agreed = EntryOf(Side.B, action.Path, copy);
                        _ = action.Kind == ActionKind.Replace ? replaced++ : copied++;
                        act = action.Kind == ActionKind.Replace ? FileAct.Replaced : FileAct.Copied;
                        break;
                }
            }
            catch (FileInUseException)
            {
                return SkipReason.InUse;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return action.Kind is ActionKind.RemoveFile or ActionKind.RemoveFolder ? SkipReason.RemoveFailed : SkipReason.CopyFailed;
            }

            Save(store, linkId, action.Path, agreed, notes, act, Side.B);

            large?.Count(Side.A, action.Path);
            return null;
        }
    }

    /// <summary>Remembers what the sides agree on now, and notes what was done for it.</summary>
    /// <param name="agreed">Null when the file is gone from both.</param>
    /// <param name="act">Null when no file was changed.</param>
    private static void Save(IStore store, Guid linkId, string path, BaselineEntry? agreed, HistoryRun notes, FileAct? act, Side side)
    {
        if (act is { } done)
        {
            notes.Write(Write, new HistoryItem(path, done, side));
        }
        else
        {
            Write(null);
        }

        void Write(HistoryNote? note)
        {
            if (agreed is null)
            {
                store.RemoveFromBaseline(linkId, [path], note);
            }
            else
            {
                store.SaveBaseline(linkId, [agreed], note);
            }
        }
    }

    /// <summary>The second is not scanned, and counts as absent, when the first is.</summary>
    private (ScanResult A, ScanResult B) ScanBoth(Guid linkId, string rootA, string rootB, CancellationToken cancellationToken)
    {
        var started = _time.GetTimestamp();
        var a = scanner.Scan(rootA, cancellationToken);
        var b = a.IsPresent ? scanner.Scan(rootB, cancellationToken) : ScanResult.Absent;
        if (b.IsPresent)
        {
            Scanned?.Invoke(linkId, _time.GetElapsedTime(started));
        }

        return (a, b);
    }

    /// <summary>What both sides hold after a copy to <paramref name="target"/>.</summary>
    private static BaselineEntry EntryOf(Side target, string path, CopiedFile copy) => target == Side.B
        ? new(path, false, copy.Size, copy.OriginalModifiedUtc, copy.Size, copy.CopyModifiedUtc, copy.Hash)
        : new(path, false, copy.Size, copy.CopyModifiedUtc, copy.Size, copy.OriginalModifiedUtc, copy.Hash);

    /// <summary>Reads the files of equal size but not equal time (R-SYN-002.C3), except those that are known since before.</summary>
    private List<ComparedFile> CompareContents(
        string rootA, string rootB, ScanResult a, ScanResult b, IReadOnlyList<ComparedFile>? known, IProgress<RunProgress>? progress,
        CancellationToken cancellationToken)
    {
        var before = (known ?? []).ToDictionary(c => c.Original.Path);
        var files = BackupPlanner.ToCompare(a, b).ToList();
        List<ComparedFile> result = [];
        foreach (var (inA, inB) in files)
        {
            if (before.GetValueOrDefault(inA.Path) is { } last && last.Original.IsSameFile(inA) && last.Backup.IsSameFile(inB))
            {
                result.Add(last);
                continue;
            }

            progress?.Report(new RunProgress(result.Count, files.Count));
            string? hash = null;
            try
            {
                hash = mover.Hash(rootA, inA.Path, cancellationToken);
                hash = hash == mover.Hash(rootB, inB.Path, cancellationToken) ? hash : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                hash = null; // counted as different, so that the user is asked
            }

            result.Add(new ComparedFile(inA, inB, hash));
        }

        return result;
    }

    /// <summary>
    /// Ends the run as stopped when one of the places is not there any more (R-PLC-003.C8): what cannot be found in it
    /// is then neither changed nor deleted. Asked after a scan, before each removal and after each failure.
    /// </summary>
    private void StopIfGone(string rootA, string rootB)
    {
        if (!scanner.IsPresent(rootA) || !scanner.IsPresent(rootB))
        {
            throw new OperationCanceledException("A place went away during the run.");
        }
    }

    private static bool IsOnFile(PlanAction action) => action.Kind is not (ActionKind.CreateFolder or ActionKind.RemoveFolder);

    private static long BytesOf(PlanAction action) =>
        IsOnFile(action) && action.Kind is not (ActionKind.RemoveFile or ActionKind.SetTime) ? action.Size : 0;

    private long LargestOn(string root) => DriveFormats.LargestFile(room.FormatOf(root));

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
