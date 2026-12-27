namespace BackSync.Core;

/// <summary>A folder that the user has chosen for a task that is not there yet.</summary>
/// <param name="IsNew">It need not exist: BackSync makes it with the start.</param>
/// <param name="Drive">What the user said about its drive, when that was not known.</param>
public sealed record ChosenFolder(string Path, bool IsNew = false, NewDrive? Drive = null)
{
    /// <summary>After how many days without a run to this folder the user is reminded (R-BAK-002.C5).</summary>
    public int RemindDays { get; init; } = TaskSetup.RemindDays;
}

/// <summary>What the four steps of the setup have collected (DLG-SETUP-01 to DLG-SETUP-05).</summary>
public sealed record TaskDraft(string Name, TaskPurpose Purpose, ChosenFolder Original, IReadOnlyList<ChosenFolder> Destinations)
{
    public TaskMode Mode { get; init; } = TaskMode.Automatic;

    /// <summary>How often a checkpoint is saved by itself; null when only the user asks for one.</summary>
    public RepeatEvery? Repeat { get; init; }

    /// <summary>For how long removed and replaced files are kept; 0 when they are not.</summary>
    public int KeepDays { get; init; } = TaskSetup.KeepDays;
}

/// <summary>The task that was made, or why there is none.</summary>
/// <param name="Folder">The destination that the refusal is about, or null when it is the original.</param>
public sealed record TaskStart(SyncTask? Task, FolderRefusal? Refusal = null, string? Folder = null);

/// <summary>A network computer or drive that is offered by its name when a folder is chosen (R-UI-001.C7).</summary>
/// <param name="Path">Where to begin to look for a folder.</param>
public sealed record PlaceOffer(string Name, string Path);

/// <summary>
/// Sets up tasks (R-UI-001). Nothing is written before <see cref="Start"/>, and nothing stays of a start that fails,
/// except that a drive which was named stays known. Everything here can take as long as opening the folders does, so it
/// is not for the thread of the user interface.
/// </summary>
public sealed class TaskSetup(
    IStore store, PlaceRegistry places, DriveRegistry drives, DriveWork work, IFileMover mover, SyncEngine engine, TimeProvider time)
{
    public const int KeepDays = 30;
    public const int RemindDays = 7;

    /// <summary>A drive that is kept somewhere else is seldom at hand (R-BAK-002.C5).</summary>
    public const int RemindDaysOffSite = 45;

    private readonly FolderPairs _pairs = new(store, places);

    /// <summary>The days after which the user is reminded of a folder, until they choose others.</summary>
    public static int RemindDaysFor(bool isOffSite) => isOffSite ? RemindDaysOffSite : RemindDays;

    /// <summary>The network computers in use and the drives that are connected.</summary>
    public IReadOnlyList<PlaceOffer> Offers()
    {
        var known = store.GetPlaces();
        var hosts = known.Where(p => p.Kind == PlaceKind.Network).Select(p => (Host: NetworkPath.HostOf(p.Location), p.Location))
            .Where(p => p.Host is not null).DistinctBy(p => p.Host!.ToUpperInvariant())
            .Select(p => new PlaceOffer(p.Host!.ToUpperInvariant(), NetworkPath.ShareOf(p.Location) ?? p.Location));
        var connected = drives.Read(() => drives.Look().Where(m => m.State is not (DriveState.Locked or DriveState.Unreadable))
            .Select(m => new PlaceOffer(m.Drive?.Name ?? m.Partition.Name, m.Partition.Root)).ToList());
        return [.. hosts.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase), .. connected];
    }

    /// <summary>For how long a new task keeps removed and replaced files unless the user says otherwise (SCR-SET-01.E2).</summary>
    public int SuggestedKeepDays => store.GetSettings().KeepDays;

    /// <summary>The drive of the folder when it is not known yet, for the user to name it.</summary>
    public Partition? NewDriveOf(string folder) => places.NewDriveOf(folder);

    /// <summary>Whether the drive of the folder is known to be kept somewhere else.</summary>
    public bool IsOffSite(string folder) =>
        places.SpotNew(folder).Spot is { DriveId: { } id } && store.GetDrives().Any(d => d.Id == id && d.OffSite);

    /// <summary>The drive or network computer of a folder by its name; null when it is on this computer.</summary>
    public string? NameOf(ChosenFolder folder) =>
        folder.Drive?.Name ?? (places.SpotNew(folder.Path).Spot is { } spot ? places.NameOf(spot) : null);

    /// <summary>Why the folder cannot be the original, before there is a destination.</summary>
    public FolderRefusal? CheckOriginal(string folder) =>
        places.Spot(folder).Refusal is { } refusal ? new FolderRefusal(refusal, PlaceSide.Source) : null;

    /// <summary>Why a destination of the draft cannot be one (R-SAF-003); null when it can.</summary>
    public FolderRefusal? Check(TaskDraft draft, ChosenFolder destination) => _pairs.Check(
        draft.Name, draft.Purpose, draft.Original.Path, destination.Path,
        [.. draft.Destinations.TakeWhile(d => !ReferenceEquals(d, destination)).Select(d => d.Path)], destination.IsNew);

    /// <summary>Why a folder cannot be one more destination of a task that is there already; null when it can.</summary>
    public FolderRefusal? Check(SyncTask task, ChosenFolder folder) => _pairs.Check(task, folder.Path, folder.IsNew);

    /// <summary>A file of the task that the drive of the folder cannot hold (R-SAF-003), or null.</summary>
    public FileEntry? TooLargeFor(StoredTask task, ChosenFolder folder, CancellationToken cancellationToken) =>
        task.TooLargeFor(Exists(folder) ? folder.Path : FolderAbove(folder.Path), cancellationToken);

    /// <summary>
    /// Adds a destination to a task that is there already, and makes its folder when it is new. Returns why it cannot be
    /// one, or null; a folder that was made for nothing is removed again.
    /// </summary>
    public FolderRefusal? Add(StoredTask task, ChosenFolder folder)
    {
        using var job = work.Begin([folder.Path]);
        if (job is null)
        {
            return new FolderRefusal(PlaceRefusal.CannotOpen);
        }

        if (Check(task.Task, folder) is { } refusal)
        {
            return refusal;
        }

        var isMissing = !Exists(folder);
        if (!Make(folder))
        {
            return new FolderRefusal(PlaceRefusal.CannotWrite);
        }

        var isDone = false;
        try
        {
            var refused = task.AddDestination(folder.Path, folder.Drive);
            isDone = refused is null;
            return refused;
        }
        finally
        {
            if (isMissing && !isDone)
            {
                RemoveEmpty(folder.Path);
            }
        }
    }

    /// <summary>What the first run has to do for a destination.</summary>
    /// <exception cref="IOException">A folder is away.</exception>
    public SetupMeasure Measure(TaskDraft draft, ChosenFolder destination, CancellationToken cancellationToken)
    {
        var existing = Exists(destination) ? destination.Path : FolderAbove(destination.Path);
        return During(
            [draft.Original.Path, destination.Path],
            stop => engine.Measure(draft.Original.Path, destination.Path, existing, draft.Purpose, draft.KeepDays, stop), cancellationToken);
    }

    /// <summary>Compares the folders of a task that keeps them the same; null when nothing has to be asked (R-UI-001.C2).</summary>
    /// <param name="nameOfB">What the user calls the place of the second folder.</param>
    /// <exception cref="IOException">A folder is away.</exception>
    public MatchComparison? Compare(
        TaskDraft draft, string nameOfB, IProgress<RunProgress>? progress, CancellationToken cancellationToken)
    {
        var second = draft.Destinations[0];
        return draft.Purpose != TaskPurpose.Same || !Exists(second)
            ? null
            : During(
                [draft.Original.Path, second.Path],
                stop => engine.Compare(draft.Original.Path, second.Path, nameOfB, progress, stop), cancellationToken);
    }

    /// <summary>
    /// Marks the folders and stores the task. The folders are judged once more when the original has its marker, because
    /// one folder with two addresses can only be told by that (R-SAF-003).
    /// </summary>
    public TaskStart Start(TaskDraft draft)
    {
        using var job = work.Begin([draft.Original.Path, .. draft.Destinations.Select(d => d.Path)]);
        if (job is null)
        {
            return new TaskStart(null, new FolderRefusal(PlaceRefusal.CannotOpen, PlaceSide.Source));
        }

        if (CheckAll() is { } refused)
        {
            return refused;
        }

        var made = new Stack<Action>();
        var isDone = false;
        try
        {
            var original = Choose(draft.Original, PlaceSide.Source);
            if (original.Place is not { } source)
            {
                return new TaskStart(null, new FolderRefusal(original.Refusal!.Value, PlaceSide.Source));
            }

            if (CheckAll() is { } same)
            {
                return same;
            }

            var links = new List<Link>();
            foreach (var destination in draft.Destinations)
            {
                var isMissing = !Exists(destination);
                if (!Make(destination))
                {
                    return new TaskStart(null, new FolderRefusal(PlaceRefusal.CannotWrite), destination.Path);
                }

                if (isMissing)
                {
                    made.Push(() => RemoveEmpty(destination.Path));
                }

                var choice = Choose(destination, PlaceSide.Destination);
                if (choice.Place is not { } place)
                {
                    return new TaskStart(null, new FolderRefusal(choice.Refusal!.Value), destination.Path);
                }

                if (place.Id == source.Id || links.Any(l => l.DestinationId == place.Id))
                {
                    return new TaskStart(null, new FolderRefusal(PlaceRefusal.AlreadyUsed), destination.Path);
                }

                links.Add(new Link(Guid.NewGuid(), place.Id, destination.RemindDays, time.GetUtcNow().UtcDateTime));
            }

            // A checkpoint is a full copy each time: it is saved when the user asks, or at the times chosen (R-CHK-002).
            var repeat = draft.Purpose == TaskPurpose.Checkpoint ? draft.Repeat : null;
            var mode = draft.Purpose != TaskPurpose.Checkpoint ? draft.Mode
                : repeat is null ? TaskMode.OnRequest : TaskMode.Automatic;
            var task = new SyncTask(
                Guid.NewGuid(), draft.Name, draft.Purpose, mode, repeat, draft.KeepDays, [], false, source.Id, links);
            store.SaveTask(task);
            isDone = true;
            return new TaskStart(task);
        }
        finally
        {
            while (!isDone && made.TryPop(out var undo))
            {
                undo();
            }
        }

        TaskStart? CheckAll() => draft.Destinations
            .Select(d => Check(draft, d) is { } refusal
                ? new TaskStart(null, refusal, refusal.Side == PlaceSide.Source ? null : d.Path)
                : null)
            .FirstOrDefault(r => r is not null);

        PlaceChoice Choose(ChosenFolder folder, PlaceSide side)
        {
            var choice = places.Choose(folder.Path, draft.Purpose, side, folder.Drive);
            made.Push(() => places.TakeBack(choice));
            return choice;
        }
    }

    /// <summary>Makes the folder unless it is there; false when it cannot be made.</summary>
    private bool Make(ChosenFolder folder)
    {
        if (Exists(folder))
        {
            return true;
        }

        try
        {
            mover.CreateFolder(folder.Path, "");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string FolderAbove(string folder)
    {
        var above = folder[..Math.Max(1, folder.LastIndexOfAny(['\\', '/']))];
        return above.EndsWith(':') ? above + '\\' : above;
    }

    private void RemoveEmpty(string folder)
    {
        try
        {
            mover.RemoveFolder(folder, "");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Something is in it by now, so it is not BackSync's to remove.
        }
    }

    private bool Exists(ChosenFolder folder) => !folder.IsNew || places.CanOpen(folder.Path);

    /// <summary>Reads folders so that Windows can still let go of their drives.</summary>
    private T During<T>(IReadOnlyList<string> folders, Func<CancellationToken, T> read, CancellationToken cancellationToken)
    {
        using var job = work.Begin(folders) ?? throw new IOException("The drive is being let go.");
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now, job.NoNewFile);
        try
        {
            return read(stop.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IOException("The drive was let go meanwhile.");
        }
    }
}
