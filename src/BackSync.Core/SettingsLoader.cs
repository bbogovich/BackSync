using System.Security.Cryptography;

namespace BackSync.Core;

/// <summary>A copy of settings that was found on a drive.</summary>
/// <param name="Computer">What the computer that wrote it is called; empty when it cannot be read.</param>
/// <param name="Drive">What the drive is called.</param>
/// <param name="Problem">Why it cannot be loaded; null when it can.</param>
/// <param name="IsOwn">This computer wrote it.</param>
public sealed record SettingsOffer(string Computer, DateTime WrittenUtc, string Drive, SettingsProblem? Problem, bool IsOwn)
{
    internal CopiedSettings? Copy { get; init; }
}

/// <summary>A folder of the copy.</summary>
/// <param name="Address">Where it was on the other computer: its path, with the name of the drive in place of a letter.</param>
/// <param name="FoundAt">Where it is now; null when it was not found.</param>
/// <param name="IsLookedForLater">It is on the network, and is opened only when the user has said that the copy is to be loaded.</param>
/// <param name="Tasks">The names of the tasks that work with it.</param>
/// <param name="IsOriginal">It is the original of one of them, or one of two folders that are kept the same.</param>
public sealed record LoadedFolder(
    Guid Id, string Address, string? FoundAt, bool IsLookedForLater, IReadOnlyList<string> Tasks, bool IsOriginal);

/// <summary>What loading a copy would bring in.</summary>
/// <param name="New">The names of the tasks that are not here yet.</param>
/// <param name="Known">The names of those that are here already. They are left as they are.</param>
/// <param name="Folders">The folders of the new ones, and of those that were loaded before and never ran.</param>
/// <param name="BringsRules">The names to leave out are taken over too, because there is no task here that they would change.</param>
/// <param name="OtherNames">Names that the other computer leaves out and this one does not, when they are not taken over.</param>
public sealed record SettingsPlan(
    IReadOnlyList<string> New, IReadOnlyList<string> Known, IReadOnlyList<LoadedFolder> Folders, bool BringsRules,
    IReadOnlyList<string> OtherNames)
{
    /// <summary>The names that the other computer leaves out.</summary>
    public IReadOnlyList<string> Names => Copy.LeaveOut.Names;

    internal CopiedSettings Copy { get; init; } = null!;
}

/// <summary>A task of the copy that was not loaded, and why.</summary>
public sealed record NotLoaded(string Task, FolderRefusal Refusal);

/// <summary>What came of loading.</summary>
/// <param name="RefusedFolder">A folder that the user has shown cannot be used; nothing was loaded then.</param>
public sealed record SettingsLoad(
    IReadOnlyList<SyncTask> Loaded, IReadOnlyList<NotLoaded> NotLoaded, Guid? RefusedFolder = null, PlaceRefusal? Refusal = null);

/// <summary>
/// Brings in the tasks of another computer from the copy on a drive (R-DAT-001.C5, C6). A loaded task has identities of
/// its own, is paused and knows nothing of what its folders held: its first run is a first match, or asks before it
/// replaces or removes anything. Everything here can take as long as opening the folders does.
/// </summary>
public sealed class SettingsLoader(
    IStore store, PlaceRegistry places, DriveRegistry drives, DriveWork work, IPlaceFolders folders, ISettingsFiles files,
    TimeProvider time)
{
    private readonly FolderPairs _pairs = new(store, places);

    /// <summary>The copies on the drives that are connected, the newest first. Nothing is written.</summary>
    public IReadOnlyList<SettingsOffer> Find()
    {
        var own = store.GetSettings().ComputerId;
        return drives.Read(() => drives.Look()
            .Where(m => m.State is DriveState.Recognised or DriveState.Unknown or DriveState.LeftAlone && !drives.IsHeld(m.Partition.Root))
            .SelectMany(m => FilesOn(m.Partition.Root).Select(f => OfferOf(f, m.Drive?.Name ?? m.Partition.Name, own)))
            .OrderBy(o => o.Problem is not null).ThenByDescending(o => o.WrittenUtc).ToList());
    }

    /// <summary>
    /// What loading would do, and which of the folders are there. No address of the network in the copy is opened, because
    /// Windows signs in to whatever such an address names.
    /// </summary>
    public SettingsPlan Plan(SettingsOffer offer)
    {
        var copy = offer.Copy ?? throw new ArgumentException("It cannot be loaded.", nameof(offer));
        var me = SettingsCopies.IdOf(store);
        var stored = store.GetTasks().ToDictionary(t => t.Id);
        var isNew = copy.Tasks.ToLookup(t => !stored.ContainsKey(IdFor(copy, t.Id, me)));
        var open = copy.Tasks.Where(t => !stored.TryGetValue(IdFor(copy, t.Id, me), out var here) || IsUntouched(here)).ToList();
        var current = CurrentPlaces(copy, me, stored);

        // Those known here are looked for as always; that can take long on a network, so nothing is kept from others meanwhile.
        var known = store.GetPlaces().Select(p => p.Id).ToHashSet();
        var found = copy.Places.Select(p => (p.Id, Here: current.GetValueOrDefault(p.Id, p.Id))).Where(p => known.Contains(p.Here))
            .Select(p => (p.Id, Path: places.Resolve(p.Here))).Where(p => p.Path is not null).ToDictionary(p => p.Id, p => p.Path!);
        drives.Read(() => FindOthers(copy, drives.Look(), id => known.Contains(current.GetValueOrDefault(id, id)), found));
        var folderList = copy.Places
            .Select(p => (Place: p, Tasks: open.Where(t => Uses(t, p.Id)).ToList())).Where(p => p.Tasks.Count > 0)
            .Select(p => FolderOf(copy, p.Place, p.Tasks, found)).ToList();
        var rules = store.GetSettings().LeaveOut;
        var bringsRules = stored.Count == 0;
        return new SettingsPlan(
            [.. isNew[true].Select(t => t.Name)], [.. isNew[false].Select(t => t.Name)], folderList, bringsRules,
            bringsRules ? [] : [.. copy.LeaveOut.Names.Except(rules.Names, PathNames.Comparer)])
        {
            Copy = copy,
        };
    }

    /// <summary>
    /// Stores the tasks that are not here yet, each of them paused. One that cannot work beside the tasks of this computer
    /// is left out and named. A task that ran here is never changed.
    /// </summary>
    /// <param name="shown">The folders that the user has shown, by <see cref="LoadedFolder.Id"/>.</param>
    public SettingsLoad Load(SettingsPlan plan, IReadOnlyDictionary<Guid, string> shown)
    {
        var copy = plan.Copy;
        var me = SettingsCopies.IdOf(store);
        var before = store.GetTasks().ToDictionary(t => t.Id);
        var current = CurrentPlaces(copy, me, before);
        var tasks = copy.Tasks.Where(t => before.TryGetValue(IdFor(copy, t.Id, me), out var here)
            ? IsUntouched(here) && shown.Keys.Any(id => Uses(t, id)) : true).ToList();

        using var job = work.Begin([.. shown.Values]);
        if (job is null)
        {
            var held = shown.FirstOrDefault(s => drives.IsHeld(s.Value), shown.First()).Key;
            return new SettingsLoad([], [], held, PlaceRefusal.CannotOpen);
        }

        var choices = new Dictionary<Guid, PlaceChoice>();
        foreach (var (id, folder) in shown.Where(s => tasks.Exists(t => Uses(t, s.Key))))
        {
            var isDestination = tasks.Exists(t => t.Destinations.Any(d => d.PlaceId == id));
            var isSame = tasks.Exists(t => t.Purpose == TaskPurpose.Same && Uses(t, id));
            var choice = places.Choose(
                folder, isSame ? TaskPurpose.Same : TaskPurpose.Backup, isDestination ? PlaceSide.Destination : PlaceSide.Source);
            if (choice.Place is null)
            {
                TakeBack(choices.Values);
                return new SettingsLoad([], [], id, choice.Refusal);
            }

            choices[id] = choice;
        }

        var had = store.GetPlaces().Select(p => p.Id).ToHashSet();
        var placeOf = Places(copy, tasks, choices, current);
        var paths = choices.Values.DistinctBy(c => c.Place!.Id).ToDictionary(c => c.Place!.Id, c => places.Last(c.Place!.Id)!.Path!);
        var (loaded, refused) = (new List<SyncTask>(), new List<NotLoaded>());
        foreach (var task in tasks)
        {
            var here = before.GetValueOrDefault(IdFor(copy, task.Id, me));
            var now = TaskOf(copy, task, me, placeOf, here);
            if (now.Links.Select(l => l.DestinationId).Append(now.SourceId).Distinct().Count() <= now.Links.Count)
            {
                refused.Add(new NotLoaded(task.Name, new FolderRefusal(PlaceRefusal.AlreadyUsed)));
            }
            else if (_pairs.Check(now, paths) is { } refusal)
            {
                refused.Add(new NotLoaded(task.Name, refusal));
            }
            else
            {
                store.SaveTask(now);
                loaded.Add(now);
            }
        }

        // What nothing needs after all is as it was before.
        var used = store.GetTasks().SelectMany(t => t.Links.Select(l => l.DestinationId).Prepend(t.SourceId)).ToHashSet();
        TakeBack(choices.Values.Where(c => !used.Contains(c.Place!.Id)));
        foreach (var place in store.GetPlaces().Where(p => !had.Contains(p.Id) && !used.Contains(p.Id)))
        {
            store.RemovePlace(place.Id);
        }

        if (before.Count == 0 && loaded.Count > 0)
        {
            store.ChangeSettings(s => s with
            {
                KeepDays = copy.KeepDays,
                LeaveOut = new LeaveOutRules(copy.LeaveOut.Temporary, copy.LeaveOut.Names),
            });
        }

        return new SettingsLoad(loaded, refused);
    }

    private static bool Uses(CopiedTask task, Guid place) => task.SourceId == place || task.Destinations.Any(d => d.PlaceId == place);

    /// <summary>It was loaded and still waits, so that nothing is lost when its folders are shown again.</summary>
    private static bool IsUntouched(SyncTask task) =>
        task.Paused && task.Links.All(l => l is { Matched: false, LastRunUtc: null, LastSuccessUtc: null });

    /// <summary>
    /// The identity that something of the copy has on this computer. It is another one than on the computer that wrote the
    /// copy, which may still be in use: checkpoints and files set aside are then never taken for those of the other. It
    /// is the same each time, so that a task is not loaded twice.
    /// </summary>
    private static Guid IdFor(CopiedSettings copy, Guid id, Guid me)
    {
        if (copy.ComputerId == me)
        {
            return id;
        }

        Span<byte> all = stackalloc byte[48];
        copy.ComputerId.TryWriteBytes(all);
        id.TryWriteBytes(all[16..]);
        me.TryWriteBytes(all[32..]);
        return new Guid(SHA256.HashData(all).AsSpan(0, 16));
    }

    private IReadOnlyList<SettingsFile> FilesOn(string root)
    {
        try
        {
            return files.Read(root);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static SettingsOffer OfferOf(SettingsFile file, string drive, Guid? own)
    {
        var (copy, problem) = file.Text is null ? (null, SettingsProblem.Damaged) : CopiedSettings.Read(file.Text);
        if (copy is not null && copy.ComputerId != file.ComputerId)
        {
            (copy, problem) = (null, SettingsProblem.Damaged);
        }

        return new SettingsOffer(copy?.Computer ?? "", copy?.WrittenUtc ?? default, drive, problem, file.ComputerId == own) { Copy = copy };
    }

    /// <summary>
    /// Which place here a place of the copy has become for the tasks that were loaded before and still wait: the user may
    /// have shown another folder for it.
    /// </summary>
    private static Dictionary<Guid, Guid> CurrentPlaces(CopiedSettings copy, Guid me, Dictionary<Guid, SyncTask> stored)
    {
        var current = new Dictionary<Guid, Guid>();
        foreach (var task in copy.Tasks)
        {
            if (stored.TryGetValue(IdFor(copy, task.Id, me), out var here) && IsUntouched(here))
            {
                current[task.SourceId] = here.SourceId;
                foreach (var link in task.Destinations)
                {
                    if (here.Links.FirstOrDefault(l => l.Id == IdFor(copy, link.Id, me)) is { } now)
                    {
                        current[link.PlaceId] = now.DestinationId;
                    }
                }
            }
        }

        return current;
    }

    /// <summary>Adds the places that are not known here and are there, each by its own marker.</summary>
    private int FindOthers(CopiedSettings copy, IReadOnlyList<DriveMatch> connected, Predicate<Guid> isKnown, Dictionary<Guid, string> found)
    {
        foreach (var place in copy.Places.Where(p => !isKnown(p.Id)))
        {
            var path = place.Kind switch
            {
                PlaceKind.Drive => On(copy, place.DriveId!.Value, connected) is { } on ? on.Partition.Root + place.Location : null,
                PlaceKind.Computer => place.Location,
                _ => null,
            };
            if (path is not null && !drives.IsHeld(path) && folders.Look(path) is { CanBeRead: true } look && look.MarkerId == place.Id)
            {
                found[place.Id] = path;
            }
        }

        return found.Count;
    }

    /// <summary>The connected drive that a drive of the copy is.</summary>
    private static DriveMatch? On(CopiedSettings copy, Guid driveId, IReadOnlyList<DriveMatch> connected)
    {
        var copied = copy.Drives.First(d => d.Id == driveId);
        var usable = connected.Where(m => m.State is DriveState.Recognised or DriveState.Unknown or DriveState.LeftAlone).ToList();
        return usable.Where(m => m.MarkerId == driveId).ToList() is [var marked] ? marked
            : usable.Where(m => m.State == DriveState.Recognised && m.Partition.Serial == copied.Serial).ToList() is [var known] ? known
            : null;
    }

    private static LoadedFolder FolderOf(CopiedSettings copy, CopiedPlace place, IReadOnlyList<CopiedTask> tasks, Dictionary<Guid, string> found)
    {
        var drive = copy.Drives.FirstOrDefault(d => d.Id == place.DriveId)?.Name;
        var address = drive is null ? place.Location : place.Location.Length == 0 ? drive : drive + '\\' + place.Location;
        var path = found.GetValueOrDefault(place.Id);
        return new LoadedFolder(
            place.Id, address, path, path is null && place.Kind == PlaceKind.Network, [.. tasks.Select(t => t.Name)],
            tasks.Any(t => t.SourceId == place.Id || t.Purpose == TaskPurpose.Same));
    }

    /// <summary>Stores the places of the tasks that are not known here, and says which place of this computer each one is.</summary>
    private Dictionary<Guid, Guid> Places(CopiedSettings copy, List<CopiedTask> tasks, Dictionary<Guid, PlaceChoice> choices, Dictionary<Guid, Guid> current)
    {
        var known = store.GetPlaces().Select(p => p.Id).ToHashSet();
        var here = new Dictionary<Guid, Guid>();
        var driveOf = new Dictionary<Guid, Guid>();
        foreach (var place in copy.Places.Where(p => tasks.Exists(t => Uses(t, p.Id))))
        {
            here[place.Id] = choices.TryGetValue(place.Id, out var choice) ? choice.Place!.Id : current.GetValueOrDefault(place.Id, place.Id);
            if (known.Contains(here[place.Id]))
            {
                continue;
            }

            if (place.DriveId is { } drive && !driveOf.ContainsKey(drive))
            {
                driveOf[drive] = DriveFor(copy, drive);
            }

            // Always with a marker: whatever else is at its address on this computer is not taken for it.
            store.SavePlace(new Place(
                place.Id, place.Name, place.Kind, place.Location, null, true, place.DriveId is { } on ? driveOf[on] : null));
        }

        return here;
    }

    /// <summary>The drive of this computer that a drive of the copy is. One that is away is known when it is connected.</summary>
    private Guid DriveFor(CopiedSettings copy, Guid driveId)
    {
        var copied = copy.Drives.First(d => d.Id == driveId);
        if (drives.Read(() => On(copy, driveId, drives.Look()) is { } on
                ? on.Drive ?? drives.SetUp(on.Partition, copied.Name, copied.OffSite) : null) is { } connected)
        {
            return connected.Id;
        }

        var all = store.GetDrives();
        if ((all.FirstOrDefault(d => d.Id == driveId) ?? all.FirstOrDefault(d => d.PartitionSerial == copied.Serial)) is { } known)
        {
            return known.Id;
        }

        store.SaveDrive(new Drive(
            driveId, drives.Unused(copied.Name), copied.Name, copied.Serial, null, null, "", 0, copied.OffSite));
        return driveId;
    }

    private SyncTask TaskOf(CopiedSettings copy, CopiedTask task, Guid me, Dictionary<Guid, Guid> placeOf, SyncTask? here)
    {
        var links = task.Destinations.Select(d => new Link(
            IdFor(copy, d.Id, me), placeOf[d.PlaceId], d.RemindDays, time.GetUtcNow().UtcDateTime)).ToList();
        return here is null
            ? new SyncTask(
                IdFor(copy, task.Id, me), task.Name, task.Purpose, task.Mode, task.Repeat, task.KeepDays, [], true,
                placeOf[task.SourceId], links)
            : here with
            {
                SourceId = placeOf[task.SourceId],
                Links = [.. here.Links.Select(l => links.Find(n => n.Id == l.Id) is { } shown ? l with { DestinationId = shown.DestinationId } : l)],
            };
    }

    private void TakeBack(IEnumerable<PlaceChoice> choices)
    {
        foreach (var choice in choices)
        {
            places.TakeBack(choice);
        }
    }
}
