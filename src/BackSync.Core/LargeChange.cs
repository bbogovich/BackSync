namespace BackSync.Core;

/// <summary>A file that a run would remove or replace, because it is gone or changed on the other side.</summary>
/// <param name="Old">The file that the run would remove or replace.</param>
/// <param name="New">What is on the side where the change arose; null when the file is gone there.</param>
public sealed record ChangedFile(FileEntry Old, FileEntry? New)
{
    /// <summary>The path as the side spells it where the change arose, if it has it.</summary>
    internal string Path => New?.Path ?? Old.Path;

    internal bool IsSame(ChangedFile other) =>
        Old.IsSameFile(other.Old) && (New is null ? other.New is null : other.New is not null && New.IsSameFile(other.New));
}

/// <summary>A path and the side on which its change arose. For a backup, side A is the original.</summary>
public sealed record SidePath(Side Arose, string Path);

/// <summary>How many of the files concerned are in a folder; the path of the chosen folder itself is empty.</summary>
public sealed record FolderCount(string Folder, int Files);

/// <summary>What a run would remove or replace on one side, when that is so much that the user is asked (R-SAF-002).</summary>
/// <param name="Arose">The side on which the files are gone or changed. For a backup, side A is the original.</param>
/// <param name="Files">The files that are still on the other side.</param>
/// <param name="Folders">The folders that the run would remove with them.</param>
/// <param name="Known">How many files the two sides last agreed on.</param>
/// <param name="Earlier">How many other files the runs of the last hour have removed or replaced already.</param>
/// <param name="IsEmpty">Whether the side where the change arose holds no file any more.</param>
public sealed record LargeChange(
    Side Arose, IReadOnlyList<ChangedFile> Files, IReadOnlyList<FileEntry> Folders, int Known, int Earlier, bool IsEmpty)
{
    /// <summary>Runs within this time are added up (R-SAF-002.C3).</summary>
    public static readonly TimeSpan Together = TimeSpan.FromHours(1);

    /// <summary>The files that are not there any more; a folder of the same name does not make up for one.</summary>
    public int Gone => Files.Count(f => f.New is not { IsFolder: false });

    public int Changed => Files.Count - Gone;

    /// <summary>The folders concerned with their numbers, the most files first.</summary>
    public IReadOnlyList<FolderCount> ByFolder() =>
    [
        .. Files.GroupBy(f => Paths.FolderOf(f.Old.Path), PathNames.Comparer)
            .Select(g => new FolderCount(g.Key, g.Count()))
            .OrderByDescending(f => f.Files).ThenBy(f => f.Folder, PathNames.Comparer),
    ];

    /// <summary>Whether the answer to <paramref name="asked"/> covers this: at most a tenth more files (R-SAF-002.C6).</summary>
    /// <remarks>A file counts as asked about as it was shown. That a side is empty now is always asked about.</remarks>
    internal bool IsCoveredBy(LargeChange asked)
    {
        var shown = asked.Files.ToDictionary(f => f.Old.Path);
        var known = Files.Count(f => shown.GetValueOrDefault(f.Old.Path) is { } before && f.IsSame(before));
        return (asked.IsEmpty || !IsEmpty) && (Files.Count - known) * 10 <= known;
    }
}

/// <summary>What was found when BackSync looked whether a large change is still there; none when it is gone.</summary>
/// <param name="Waiting">The files that go on waiting for the user.</param>
public sealed record LargeChangeLook(IReadOnlyList<LargeChange> Large, IReadOnlyList<SidePath> Waiting);

/// <summary>What a planned run would remove or replace because of one side.</summary>
/// <param name="Now">The scan of the side where the changes arose.</param>
internal sealed record PlannedChanges(Side Arose, ScanResult Now, IReadOnlyList<ChangedFile> Files, IReadOnlyList<FileEntry> Folders)
{
    public static PlannedChanges Of(BackupPlan plan, ScanResult original, IReadOnlyList<BaselineEntry> baseline)
    {
        var known = baseline.ToDictionary(e => e.Path, PathNames.Comparer);
        return new(
            Side.A, original,
            [
                .. plan.Actions
                    .Where(a => a.Kind == ActionKind.RemoveFile || (a.Kind == ActionKind.Replace && !IsOnlyInBackup(a)))
                    .Select(a => new ChangedFile(a.Backup!, a.Original)),
            ],
            [.. plan.Actions.Where(a => a.Kind == ActionKind.RemoveFolder).Select(a => a.Backup!)]);

        // Changed in the backup by hand: it is restored without a question (R-BAK-001.C5).
        bool IsOnlyInBackup(PlanAction action) =>
            known.GetValueOrDefault(action.Path) is { IsFolder: false } last
            && SyncPlanner.IsSame(action.Original!, last.SizeA, last.TimeAUtc);
    }

    public static PlannedChanges Of(SyncPlan plan, Side arose, ScanResult now)
    {
        // The user has decided about each file in question, so those are not asked about again.
        var steps = plan.Steps.Where(s => s.Target != arose && s.Answers is null).ToList();
        return new(
            arose, now,
            [
                .. steps.Where(s => s.Kind == StepKind.RemoveFile || s is { Kind: StepKind.Copy, Old: not null })
                    .Select(s => new ChangedFile(s.Old!, s.New)),
            ],
            [.. steps.Where(s => s.Kind == StepKind.RemoveFolder).Select(s => s.Old!)]);
    }
}

/// <summary>Finds the changes of a run that are unusually large, and remembers them until they are gone or agreed to (R-SAF-002).</summary>
/// <param name="leaveOut">What is left out counts neither as changed nor as one of the files that there are.</param>
internal sealed class LargeChangeCheck(IStore store, Guid linkId, LeaveOutRules leaveOut, TimeProvider time)
{
    private const int LeastFiles = 20;

    /// <summary>One in four of the files that both sides last agreed on.</summary>
    private const int LeastShare = 4;

    private readonly HashSet<(Side Arose, string PathKey)> _counted = [];
    private List<SidePath> _unseen = [];
    private bool _hasWaited;

    private DateTime NowUtc => time.GetUtcNow().UtcDateTime;

    public IReadOnlyList<LargeChange> Large { get; private set; } = [];

    /// <summary>
    /// The files that have to wait: those of the large changes, and those of an earlier one that may still be there
    /// although they cannot be seen now.
    /// </summary>
    public IReadOnlyList<SidePath> Waiting => [.. _unseen, .. Large.SelectMany(l => l.Files.Select(f => new SidePath(l.Arose, f.Path)))];

    internal static bool IsMany(int count, int files) => count >= LeastFiles && (long)count * LeastShare >= files;

    /// <param name="skipped">Paths that the plan leaves alone, so that nothing is known about a change below them.</param>
    public void Look(IReadOnlyList<BaselineEntry> baseline, IReadOnlyList<SkippedPath> skipped, params IReadOnlyList<PlannedChanges> sides)
    {
        var recent = store.GetRecentChanges(linkId, NowUtc - LargeChange.Together);
        var waiting = store.GetWaiting(linkId);
        var files = baseline.Count(e => !e.IsFolder && !leaveOut.LeavesOut(e.Path));
        List<LargeChange> large = [];
        foreach (var side in sides.Where(s => s.Files.Count > 0))
        {
            var planned = side.Files.Select(f => f.Path).ToHashSet(PathNames.Comparer);
            var earlier = recent.Count(r => r.Arose == side.Arose && !planned.Contains(r.Path));
            var isEmpty = side.Now.Entries.All(e => e.IsFolder);
            var count = planned.Count + earlier;
            if (isEmpty || IsMany(count, files)
                || waiting.Any(w => w.Arose == side.Arose && planned.Contains(w.Path)))
            {
                large.Add(new LargeChange(side.Arose, side.Files, side.Folders, files, earlier, isEmpty));
            }

            _counted.UnionWith(side.Files.Select(f => (side.Arose, PathNames.Key(f.Path))));
        }

        if (waiting.Count > 0)
        {
            var left = skipped.Select(s => s.Path).ToHashSet(PathNames.Comparer);
            _unseen = [.. waiting.Where(w => Paths.Above(w.Path).Prepend(w.Path).Any(left.Contains) || leaveOut.LeavesOut(w.Path))];
        }

        _hasWaited = waiting.Count > 0;
        Large = large;
    }

    /// <summary>Whether the user has agreed to each of the large changes, if there are any.</summary>
    public bool IsAgreed(IReadOnlyList<LargeChange>? agreed) =>
        Large.All(l => agreed?.Any(a => a.Arose == l.Arose && l.IsCoveredBy(a)) == true);

    /// <summary>
    /// Whether nothing has to wait for the user; what has to is remembered, also over a restart. After an answer the
    /// count of the last hour starts again.
    /// </summary>
    public bool MayGoAhead(IReadOnlyList<LargeChange>? agreed)
    {
        if (_hasWaited || Large.Count > 0)
        {
            store.SetWaiting(linkId, Waiting);
        }

        if (!IsAgreed(agreed))
        {
            return false;
        }

        if (Large.Count > 0)
        {
            _counted.Clear();
            store.ForgetRecentChanges(linkId);
        }

        return true;
    }

    /// <summary>Counts a file that was removed or replaced, for the runs of the next hour (C3).</summary>
    public void Count(Side arose, string path)
    {
        if (_counted.Contains((arose, PathNames.Key(path))))
        {
            store.AddRecentChange(linkId, new SidePath(arose, path), NowUtc);
        }
    }

    /// <summary>The run has reached its end, so what was agreed to waits no longer.</summary>
    public void End()
    {
        if (Large.Count > 0)
        {
            store.SetWaiting(linkId, _unseen);
        }
    }
}
