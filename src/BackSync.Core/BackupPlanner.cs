namespace BackSync.Core;

/// <summary>What to do with a path of the backup.</summary>
public enum ActionKind
{
    CreateFolder,
    Copy,
    Replace,

    /// <summary>The contents are equal; the file only gets the original's time.</summary>
    SetTime,
    RemoveFile,
    RemoveFolder,
}

/// <summary>One change to the backup, and what each side held when it was planned. There is no way to express a change to the original.</summary>
/// <param name="Original">What the scan of the original found; null when there was nothing.</param>
/// <param name="Backup">What the backup holds when the action's turn comes; null when that is nothing.</param>
public sealed record PlanAction(ActionKind Kind, string Path, FileEntry? Original, FileEntry? Backup)
{
    /// <summary>The path as the backup spells it (R-CPY-003.C4).</summary>
    public string Target { get; init; } = Backup?.Path ?? Path;

    /// <summary>The size of the file to copy.</summary>
    public long Size => Original?.Size ?? 0;

    /// <summary>The size of the file it replaces.</summary>
    public long OldSize => Backup?.Size ?? 0;
}

/// <summary>What makes the backup equal to the original.</summary>
/// <param name="Actions">In the order in which they are carried out.</param>
/// <param name="FolderTimes">Folders of the original whose time the backup's get at the end, with their path there, the deepest first.</param>
/// <param name="Skipped">Paths that are left as they are.</param>
public sealed record BackupPlan(
    IReadOnlyList<PlanAction> Actions, IReadOnlyList<FileEntry> FolderTimes, IReadOnlyList<SkippedPath> Skipped);

/// <summary>Plans a live backup from two scans, with no access to files or the clock (A-CORE-1).</summary>
public static class BackupPlanner
{
    // FAT and exFAT store times less exactly than NTFS does.
    internal static readonly TimeSpan TimeTolerance = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Plans what makes the backup equal to the original. Nothing at or below a path that either scan skipped is
    /// touched: what is there may exist in the original. The same holds for what either scan left out because of its name. Which paths are one path is up to <see cref="PathNames"/>.
    /// </summary>
    /// <param name="equal">Files of the original whose contents are known to be those of the backup.</param>
    /// <param name="largest">The size of the largest file that the backup's drive can hold.</param>
    /// <param name="baseline">Tells which files were put back since the last run (R-RST-002.C7).</param>
    public static BackupPlan Plan(ScanResult original, ScanResult backup, IReadOnlySet<string>? equal = null, long largest = long.MaxValue,
        IReadOnlyList<BaselineEntry>? baseline = null)
    {
        var names = PathNames.Comparer;
        var skipped = new List<SkippedPath>();
        var blocked = new Dictionary<string, SkipReason>(names);
        foreach (var skip in original.Skipped.Concat(backup.Skipped))
        {
            if (blocked.TryAdd(skip.Path, skip.Reason))
            {
                skipped.Add(skip);
            }
        }

        // Left out by either scan: the names to leave out may have been changed between the two.
        var leftOut = original.LeftOut.Concat(backup.LeftOut).ToHashSet(names);

        // A file that was put back with the size and time of the last run has other contents all the same.
        var changed = (baseline ?? []).Where(e => e.SizeA == BaselineEntry.Changed).Select(e => e.Path).ToHashSet(names);
        var wanted = Index(original);
        var present = Index(backup);

        // An earlier version of a file that has become too large stays. What is not in the backup keeps no folder there.
        List<SkippedPath> absent = [];
        foreach (var (path, entry) in wanted)
        {
            var known = present.GetValueOrDefault(path);
            SkipReason? reason = !entry.IsFolder && entry.Size > largest ? SkipReason.TooLarge
                : known?.IsFolder != entry.IsFolder && WindowsNames.Find(Paths.NameOf(path)) is not null ? SkipReason.NameNotAllowed
                : null;
            if (reason is { } why && known is not null)
            {
                blocked.TryAdd(path, why);
            }
            else if (reason is { } whyNot)
            {
                absent.Add(new SkippedPath(path, whyNot));
            }
        }

        // The folders that hold something that stays.
        var held = blocked.Keys.Concat(leftOut).SelectMany(Paths.Above).ToHashSet(names);

        // What is in the way of a file or folder of the original goes first, with all that is in it.
        var inTheWay = new HashSet<string>(names);
        foreach (var (path, entry) in wanted)
        {
            if (present.TryGetValue(path, out var known) && known.IsFolder != entry.IsFolder && WhyBlocked(path) is null)
            {
                if (held.Contains(path))
                {
                    blocked.Add(path, SkipReason.FileAndFolder);
                }
                else
                {
                    inTheWay.Add(path);
                }
            }
        }

        absent.ForEach(s => blocked.TryAdd(s.Path, s.Reason));
        var reported = skipped.Select(s => s.Path).ToHashSet();
        List<PlanAction> clearFiles = [], clearFolders = [], creates = [], files = [], removals = [], folderRemovals = [];

        // A folder's path is a prefix of the paths in it, so it sorts before them.
        foreach (var entry in original.Entries.OrderBy(e => e.Path, StringComparer.Ordinal))
        {
            var known = inTheWay.Contains(entry.Path) ? null : present.GetValueOrDefault(entry.Path);
            if (IsLeftOut(entry.Path))
            {
                continue;
            }

            if (WhyBlocked(entry.Path) is { } reason)
            {
                if (reported.Add(entry.Path))
                {
                    skipped.Add(new SkippedPath(entry.Path, reason));
                }
            }
            else if (known is null)
            {
                (entry.IsFolder ? creates : files).Add(
                    new PlanAction(entry.IsFolder ? ActionKind.CreateFolder : ActionKind.Copy, entry.Path, entry, null)
                    {
                        Target = Paths.SpelledIn(present, entry.Path),
                    });
            }
            else if (!entry.IsFolder && (Differs(entry, known) || changed.Contains(entry.Path)))
            {
                var isEqual = equal?.Contains(entry.Path) == true;
                files.Add(new PlanAction(isEqual ? ActionKind.SetTime : ActionKind.Replace, entry.Path, entry, known));
            }
        }

        foreach (var entry in backup.Entries.OrderBy(e => e.Path, StringComparer.Ordinal))
        {
            var isInTheWay = inTheWay.Count > 0 && Paths.Above(entry.Path).Prepend(entry.Path).Any(inTheWay.Contains);
            if ((wanted.ContainsKey(entry.Path) && !isInTheWay) || IsLeftOut(entry.Path) || WhyBlocked(entry.Path) is not null)
            {
                continue;
            }

            if (!entry.IsFolder)
            {
                (isInTheWay ? clearFiles : removals).Add(Remove(ActionKind.RemoveFile, entry));
            }
            else if (!held.Contains(entry.Path))
            {
                (isInTheWay ? clearFolders : folderRemovals).Add(Remove(ActionKind.RemoveFolder, entry));
            }
        }

        clearFolders.Reverse();
        folderRemovals.Reverse();
        PlanAction[] actions = [.. clearFiles, .. clearFolders, .. creates, .. files, .. removals, .. folderRemovals];

        // Changing what is in a folder changes its time.
        var touched = creates.Select(a => a.Path)
            .Concat(actions.Where(a => a.Kind != ActionKind.SetTime).Select(a => a.Path).Concat(backup.Leftovers)
                .SelectMany(p => Paths.Above(p).Take(1)))
            .ToHashSet(names);
        var folderTimes = original.Entries
            .Where(e => e.IsFolder && !IsLeftOut(e.Path) && WhyBlocked(e.Path) is null
                && (touched.Contains(e.Path) || !present.TryGetValue(e.Path, out var known) || TimeDiffers(e, known)))
            .OrderByDescending(e => e.Path, StringComparer.Ordinal)
            .Select(e => e with
            {
                Path = present.TryGetValue(e.Path, out var known) && known.IsFolder ? known.Path : Paths.SpelledIn(present, e.Path),
            });
        return new BackupPlan(actions, [.. folderTimes], skipped);

        PlanAction Remove(ActionKind kind, FileEntry entry) => new(kind, entry.Path, wanted.GetValueOrDefault(entry.Path), entry);

        Dictionary<string, FileEntry> Index(ScanResult side)
        {
            var index = new Dictionary<string, FileEntry>(names);
            foreach (var entry in side.Entries)
            {
                if (!index.TryAdd(entry.Path, entry))
                {
                    blocked.TryAdd(entry.Path, SkipReason.SameName);
                }
            }

            return index;
        }

        bool IsLeftOut(string path) => leftOut.Count > 0 && Paths.Above(path).Prepend(path).Any(leftOut.Contains);

        // The reason that the path, or a folder above it, must be left alone.
        SkipReason? WhyBlocked(string path)
        {
            if (blocked.Count > 0)
            {
                foreach (var each in Paths.Above(path).Prepend(path))
                {
                    if (blocked.TryGetValue(each, out var reason))
                    {
                        return reason;
                    }
                }
            }

            return null;
        }
    }

    /// <summary>The files whose contents have to be compared on the first run: of the same size, but not the same time.</summary>
    public static IEnumerable<(FileEntry Original, FileEntry Backup)> ToCompare(ScanResult original, ScanResult backup) =>
        Files(original, backup).Where(f => f.Original.Size == f.Backup.Size && Differs(f.Original, f.Backup));

    /// <summary>What both sides hold already, to be remembered after the first run's match.</summary>
    internal static IEnumerable<BaselineEntry> Kept(ScanResult original, ScanResult backup, BackupPlan plan)
    {
        var left = plan.Skipped.Select(s => s.Path).ToHashSet(PathNames.Comparer);
        return Files(original, backup)
            .Where(f => !Differs(f.Original, f.Backup) && !left.Contains(f.Original.Path))
            .Select(f => new BaselineEntry(
                f.Original.Path, false, f.Original.Size, f.Original.ModifiedUtc, f.Backup.Size, f.Backup.ModifiedUtc));
    }

    private static IEnumerable<(FileEntry Original, FileEntry Backup)> Files(ScanResult original, ScanResult backup)
    {
        var present = backup.Entries.Where(e => !e.IsFolder).ToLookup(e => e.Path, PathNames.Comparer);
        return original.Entries.Where(e => !e.IsFolder && present.Contains(e.Path)).Select(e => (e, present[e.Path].First()));
    }

    private static bool Differs(FileEntry a, FileEntry b) => a.Size != b.Size || TimeDiffers(a, b);

    internal static bool TimeDiffers(FileEntry a, FileEntry b) => (a.ModifiedUtc - b.ModifiedUtc).Duration() > TimeTolerance;
}
