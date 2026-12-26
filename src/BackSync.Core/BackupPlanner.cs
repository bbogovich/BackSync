namespace BackSync.Core;

/// <summary>What to do with a path of the backup.</summary>
public enum ActionKind
{
    CreateFolder,
    Copy,
    Replace,
}

/// <summary>One change to the backup. There is no way to express a change to the original.</summary>
/// <param name="Size">The size of the file to copy.</param>
/// <param name="OldSize">The size of the file it replaces.</param>
public sealed record PlanAction(ActionKind Kind, string Path, long Size = 0, long OldSize = 0);

/// <summary>The changes to the backup, folders first, and the paths of the original that are left out.</summary>
public sealed record BackupPlan(IReadOnlyList<PlanAction> Actions, IReadOnlyList<SkippedPath> Skipped);

/// <summary>Plans a live backup from two scans, with no access to files or the clock (A-CORE-1).</summary>
public static class BackupPlanner
{
    // FAT and exFAT store times less exactly than NTFS does.
    internal static readonly TimeSpan TimeTolerance = TimeSpan.FromSeconds(2);

    /// <summary>Plans what makes the backup hold every file of the original. Files only the backup has are left alone.</summary>
    public static BackupPlan Plan(ScanResult original, ScanResult backup)
    {
        var present = new Dictionary<string, FileEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in backup.Entries)
        {
            present[entry.Path] = entry;
        }

        var actions = new List<PlanAction>();
        var skipped = new List<SkippedPath>(original.Skipped);
        var blocked = new Dictionary<string, SkipReason>(StringComparer.OrdinalIgnoreCase);
        foreach (var skip in backup.Skipped)
        {
            blocked[skip.Path] = skip.Reason;
        }

        // A folder's path is a prefix of the paths in it, so it sorts before them.
        foreach (var entry in original.Entries.OrderBy(e => !e.IsFolder).ThenBy(e => e.Path, StringComparer.Ordinal))
        {
            var known = present.GetValueOrDefault(entry.Path);
            if (known is not null && known.IsFolder != entry.IsFolder)
            {
                blocked[entry.Path] = SkipReason.FileAndFolder;
            }

            if (FindBlock(blocked, entry.Path) is { } reason)
            {
                skipped.Add(new SkippedPath(entry.Path, reason));
            }
            else if (known is null)
            {
                actions.Add(new PlanAction(entry.IsFolder ? ActionKind.CreateFolder : ActionKind.Copy, entry.Path, entry.Size));
            }
            else if (!entry.IsFolder && Differs(entry, known))
            {
                actions.Add(new PlanAction(ActionKind.Replace, entry.Path, entry.Size, known.Size));
            }
        }

        return new BackupPlan(actions, skipped);
    }

    private static bool Differs(FileEntry a, FileEntry b) =>
        a.Size != b.Size || (a.ModifiedUtc - b.ModifiedUtc).Duration() > TimeTolerance;

    /// <summary>Finds the reason that the path, or a folder above it, must be left alone.</summary>
    private static SkipReason? FindBlock(Dictionary<string, SkipReason> blocked, string path)
    {
        for (var end = path.Length; blocked.Count > 0 && end > 0; end = path.LastIndexOf('/', end - 1))
        {
            if (blocked.TryGetValue(path[..end], out var reason))
            {
                return reason;
            }
        }

        return null;
    }
}
