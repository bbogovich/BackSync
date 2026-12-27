namespace BackSync.Core;

/// <summary>
/// Puts files back: from a checkpoint, from a backup or checkpoint on a drive that this computer does not know, and from
/// the files that were set aside (R-RST-002). Nothing that is there is lost by it, and what it reads from stays as it is.
/// </summary>
/// <remarks>
/// Paths in lists and records come from drives that others can write to. None is followed out of the folder it is for.
/// </remarks>
public sealed partial class FileRestorer(
    IStore store, PlaceRegistry places, DriveWork work, Scheduler scheduler, FileMover mover, CheckpointStore checkpoints,
    IScanner scanner, IDriveRoom room, TimeProvider time) : IFileRestorer
{
    private readonly IStore _store = store;
    private readonly PlaceRegistry _places = places;
    private readonly FileMover _mover = mover;
    private readonly IDriveRoom _room = room;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Copies the files to their old paths, where a present file is set aside first, or into a folder in which nothing is
    /// replaced (C1 to C4). Each file is the old one or the new one, however it ends. It waits for runs on these folders.
    /// </summary>
    public RestoreResult PutBack(
        RestoreSource source, IReadOnlyList<CheckpointFile> files, RestoreTarget target, Action<RestoreProgress>? progress,
        CancellationToken cancellationToken)
    {
        var rule = new SetAsideRule(
            source.Checkpoint?.TaskId ?? Guid.Empty, source.Checkpoint?.TaskName ?? "", Now,
            _store.GetTasks().FirstOrDefault(t => t.Id == source.Checkpoint?.TaskId)?.KeepDays ?? 0).ForPuttingBack();
        return InTurn(() => RootOf(source), target, rule, session => session.PutBack(files, progress),
            hasList: source.Checkpoint is not null, cancellationToken);
    }

    /// <summary>The folder that the paths of the copy are below; null when it is away.</summary>
    private string? RootOf(RestoreSource source)
    {
        var root = source.PlaceId is { } place ? _places.Look(place).Path : source.Root;
        return root is null || !Directory.Exists(root) ? null
            : source.Checkpoint is { } checkpoint ? CheckpointStore.FolderOf(root, checkpoint)
            : source.MarkerId is { } id && Marker.Place.ReadIn(root) != id ? null
            : root;
    }

    private string? RootOf(RestoreTarget target) =>
        target.PlaceId is { } place ? _places.Look(place).Path : Directory.Exists(target.Folder) ? target.Folder : null;

    /// <summary>Does it once no run uses the folders, and tells the tasks that there is something new for them.</summary>
    /// <param name="findSource">Null when nothing is read from another folder.</param>
    private RestoreResult InTurn(
        Func<string?>? findSource, RestoreTarget target, SetAsideRule rule, Func<Session, RestoreResult> act, bool hasList,
        CancellationToken cancellationToken)
    {
        RestoreResult Ended(RestoreOutcome outcome) => new(outcome, target);

        try
        {
            var from = findSource?.Invoke();
            if (findSource is not null && from is null)
            {
                return Ended(RestoreOutcome.SourceAway);
            }

            if (RootOf(target) is not { } to)
            {
                return Ended(RestoreOutcome.TargetAway);
            }

            if (IsRefused(to, from))
            {
                return Ended(RestoreOutcome.TargetRefused);
            }

            Session session;
            RestoreResult result;
            string[] read = from is null ? [] : [from];
            using (var request = scheduler.Ask(read, [to]))
            using (request.Take(cancellationToken))
            {
                // It may have waited for hours.
                if (findSource?.Invoke() != from)
                {
                    return Ended(RestoreOutcome.SourceAway);
                }

                if (RootOf(target) != to)
                {
                    return Ended(RestoreOutcome.TargetAway);
                }

                using var job = work.Begin([.. read, to]);
                if (job is null)
                {
                    return Ended(RestoreOutcome.DriveLetGo);
                }

                using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
                session = new Session(this, from, hasList, to, target, rule, job.NoNewFile, stop.Token);
                result = act(session);
            }

            foreach (var link in session.Tasks.Links)
            {
                scheduler.Need(link);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            return Ended(RestoreOutcome.Stopped); // while it waited
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Only finding the folders can end here: each file has its own reasons.
            return Ended(RootOf(target) is null ? RestoreOutcome.TargetAway : RestoreOutcome.SourceAway);
        }
    }

    /// <summary>
    /// Whether nothing is put there: the next run of a backup would remove it, and a checkpoint stays as it is.
    /// </summary>
    private bool IsRefused(string to, string? from) =>
        (from is not null && Partition.Below(from, to) is not null)
        || Path.GetFullPath(to).Split('\\', '/').Any(
            n => n.Equals(CheckpointStore.HomeName, StringComparison.OrdinalIgnoreCase)
                || PlaceMarker.IsFolder(n) || Marker.Drive.IsFolder(n))
        || BackupFolders().Any(b => Partition.Below(b, to) is not null);

    private List<string> BackupFolders() =>
    [
        .. _store.GetTasks().Where(t => t.Purpose == TaskPurpose.Backup)
            .SelectMany(t => t.Links).Select(l => _places.Look(l.DestinationId).Path).OfType<string>(),
    ];
}
