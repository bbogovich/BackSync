namespace BackSync.Core;

/// <summary>
/// Reads every file of the backups and checkpoints on a drive or network place and compares it with the SHA-256 that was
/// stored when it was copied (R-HLT-003). A two-way sync is no backup, and is not checked.
/// </summary>
/// <remarks>
/// Windows may answer a read from its memory instead of the drive when the file was used shortly before, so a check
/// says that BackSync got the right contents, and right after a copy it says little about the drive itself.
/// </remarks>
public sealed partial class DriveChecker(
    IStore store, ICheckStore checks, PlaceRegistry places, DriveWork work, Scheduler scheduler, FileMover mover,
    CheckpointStore checkpoints, IScanner scanner, TimeProvider time, HistoryLog? history = null) : IDriveChecker
{
    /// <summary>After this long without a complete check the user is reminded (C6).</summary>
    public const int MonthsToReminder = 6;

    // For the nested ones.
    private IStore Store => store;

    private ICheckStore Checks => checks;

    private PlaceRegistry Places => places;

    private DriveWork Work => work;

    private Scheduler Scheduler => scheduler;

    private FileMover Mover => mover;

    private CheckpointStore Checkpoints => checkpoints;

    private IScanner Scanner => scanner;

    private TimeProvider Time => time;

    private HistoryLog? History => history;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public IReadOnlyList<CheckTarget> Read()
    {
        var known = checks.GetChecks().ToDictionary(c => c.Target);
        return [.. Targets().Select(t => new CheckTarget(
            t.Id, t.Name, known.GetValueOrDefault(t.Id) ?? new DriveCheck(t.Id), StillDamaged(t))
        {
            IsNetwork = t.Network is not null,
        })];
    }

    public IReadOnlyList<CheckTarget> TakeReminders()
    {
        List<CheckTarget> due = [];
        foreach (var target in Targets())
        {
            var state = checks.GetChecks().FirstOrDefault(c => c.Target == target.Id) ?? new DriveCheck(target.Id);

            // What was read first is as old as the start of the check, so that is what counts.
            var since = (state.Last?.StartedUtc ?? target.Links.Min(l => l.Link.CreatedUtc)).AddMonths(MonthsToReminder);
            if (Now >= since && !(state.RemindedUtc >= since))
            {
                checks.SaveCheckReminder(target.Id, Now);
                due.Add(new CheckTarget(target.Id, target.Name, state, []));
            }
        }

        return due;
    }

    public CheckOutcome Check(Guid target, Action<CheckProgress>? progress, CancellationToken cancellationToken) =>
        Targets().FirstOrDefault(t => t.Id == target) is { } known
            ? new Session(this, known, progress, cancellationToken).Go()
            : CheckOutcome.Away;

    /// <summary>The drives and network places on which there is something to check.</summary>
    private List<Target> Targets()
    {
        var tasks = store.GetTasks().Where(t => t.Purpose != TaskPurpose.Same).ToList();
        var known = store.GetPlaces().ToDictionary(p => p.Id);
        var links = tasks.SelectMany(t => t.Links.Select(l => new Copy(t, l, known[l.DestinationId]))).ToList();
        IEnumerable<Target> all =
        [
            .. store.GetDrives().Select(d => new Target(d.Id, d.Name, d.Id.ToString(), null, [.. links.Where(l => l.Place.DriveId == d.Id)])),
            .. known.Values.Where(p => p.Kind == PlaceKind.Network).Select(p => new Target(
                p.Id, p.Name, NetworkPath.HostOf(p.Location) ?? p.Id.ToString(), p, [.. links.Where(l => l.Place.Id == p.Id)])),
        ];
        return [.. all.Where(t => t.Links.Count > 0)];
    }

    /// <summary>Without what has gone since: a task, or a checkpoint that was deleted.</summary>
    private List<DamagedCopy> StillDamaged(Target target) =>
        [.. checks.GetDamaged(target.Id).GroupBy(d => (d.Part, d.TakenUtc, d.Folder)).Where(p => IsStillThere(target, p.Key.Part, p.Key.TakenUtc is not null, p.Key.Folder)).SelectMany(p => p)];

    private bool IsStillThere(Target target, Guid part, bool isCheckpoint, string folder)
    {
        if (!isCheckpoint)
        {
            return target.Links.Any(l => l.Link.Id == part);
        }

        // While the drive is away nobody deletes a checkpoint on it.
        var homes = target.Links.Where(l => l.Task.Purpose == TaskPurpose.Checkpoint).Select(l => places.Last(l.Place.Id)?.Path).ToList();
        return homes.Count > 0 && (homes.Contains(null) || homes.Exists(h => Directory.Exists(Paths.Full(h!, folder))));
    }

    private string? RootOf(Target target) => target.Network is { } place ? places.Look(place.Id).Path : places.RootOf(target.Id);

    /// <summary>The place that a copy is in, by its task.</summary>
    private sealed record Copy(SyncTask Task, Link Link, Place Place);

    /// <param name="Shared">What the scheduler keeps free for the check.</param>
    private sealed record Target(Guid Id, string Name, string Shared, Place? Network, IReadOnlyList<Copy> Links);
}
