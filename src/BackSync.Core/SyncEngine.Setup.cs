namespace BackSync.Core;

/// <summary>What the first run of a task will have to do, measured before the task is there (R-UI-001.C4).</summary>
/// <param name="Files">The files that the task is about.</param>
/// <param name="Bytes">Their size.</param>
/// <param name="Needed">The room that the copies take in the destination.</param>
/// <param name="Free">The room that is free there, or null when it is not known.</param>
/// <param name="Missing">What is missing there; 0 when everything fits.</param>
/// <param name="MissingInOriginal">The same for the original, which only gets files when two folders are kept the same.</param>
/// <param name="TooLarge">The largest file that a drive cannot hold because of its format (R-CPY-003.C2).</param>
/// <param name="OnlineOnly">Files that are not on this computer, and so cannot be copied.</param>
public sealed record SetupMeasure(
    int Files, long Bytes, long Needed, long? Free, long Missing, long MissingInOriginal, FileEntry? TooLarge, int OnlineOnly);

/// <summary>What the setup of a task asks before anything is written.</summary>
public sealed partial class SyncEngine
{
    /// <summary>Compares two folders that are to be kept the same; null when only one of them holds files (R-UI-001.C2).</summary>
    /// <exception cref="IOException">One of the folders is away.</exception>
    public MatchComparison? Compare(
        string rootA, string rootB, string nameOfB, IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        var (a, b) = (ScanPresent(rootA, cancellationToken), ScanPresent(rootB, cancellationToken));
        if (!HoldsFiles(a) || !HoldsFiles(b))
        {
            return null;
        }

        var compared = CompareContents(rootA, rootB, a, b, null, progress, cancellationToken);
        if (!scanner.IsPresent(rootA) || !scanner.IsPresent(rootB))
        {
            throw new IOException("A folder went away while it was compared.");
        }

        var plan = SyncPlanner.Plan(a, b, [], LargestOn(rootA), LargestOn(rootB), new MatchRules(compared, nameOfB, null), null);
        return Comparison(plan, compared);
    }

    /// <param name="existing">The destination, or the folder that it will be made in when it is not there yet.</param>
    /// <exception cref="IOException">The original is away.</exception>
    public SetupMeasure Measure(
        string original, string destination, string existing, TaskPurpose purpose, int keepDays, CancellationToken cancellationToken)
    {
        var rule = new SetAsideRule(Guid.Empty, "", _time.GetUtcNow().UtcDateTime, keepDays);
        var a = ScanPresent(original, cancellationToken);

        // Of a checkpoint every file is copied, whatever the folder holds already (R-CHK-001.C2).
        var b = destination == existing && purpose != TaskPurpose.Checkpoint
            ? ScanPresent(destination, cancellationToken)
            : new ScanResult(true, [], []);
        var files = a.Entries.Where(e => !e.IsFolder).ToList();
        long toA = 0, toB;
        IEnumerable<FileEntry> tooLarge = files.Where(f => f.Size > LargestOn(existing));
        if (purpose == TaskPurpose.Same)
        {
            var plan = SyncPlanner.Plan(a, b, [], LargestOn(original), LargestOn(existing));
            toA = RoomFor(plan.Steps.SelectMany(s => CopiesTo(Side.A, s)), rule);
            toB = RoomFor(plan.Steps.SelectMany(s => CopiesTo(Side.B, s)), rule);
            tooLarge = tooLarge.Concat(b.Entries.Where(e => !e.IsFolder && e.Size > LargestOn(original)));
            var known = files.Select(f => f.Path).ToHashSet(PathNames.Comparer);
            files.AddRange(b.Entries.Where(e => !e.IsFolder && !known.Contains(e.Path)));
        }
        else
        {
            toB = RoomFor(
                BackupPlanner.Plan(a, b, largest: LargestOn(existing)).Actions
                    .Where(x => x.Kind is ActionKind.Copy or ActionKind.Replace).Select(x => (x.Size, x.OldSize)),
                rule);
        }

        var there = room.RoomOn(existing);
        return new SetupMeasure(
            files.Count, files.Sum(f => f.Size), toB, there?.Free, there?.MissingFor(toB) ?? 0,
            room.RoomOn(original)?.MissingFor(toA) ?? 0, tooLarge.MaxBy(f => f.Size),
            a.Skipped.Concat(b.Skipped).Count(s => s.Reason == SkipReason.OnlineOnly));
    }

    private ScanResult ScanPresent(string root, CancellationToken cancellationToken) =>
        scanner.Scan(root, cancellationToken) is { IsPresent: true } found ? found : throw new IOException($"{root} is away.");
}
