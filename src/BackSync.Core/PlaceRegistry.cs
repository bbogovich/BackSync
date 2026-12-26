using System.Collections.Concurrent;

namespace BackSync.Core;

/// <summary>What Windows knows about a drive letter (A-WIN-1.K1).</summary>
public interface IDriveLetters
{
    /// <summary>Whether the letter, such as "N:", leads to another computer.</summary>
    bool IsNetwork(string letter);

    /// <summary>The network address behind the letter, or null when Windows cannot name one.</summary>
    string? NetworkAddress(string letter);
}

/// <summary>What a folder is to a task.</summary>
public enum PlaceSide
{
    Source,
    Destination,
}

/// <summary>Why a folder cannot be a place.</summary>
public enum PlaceRefusal
{
    /// <summary>It is missing or cannot be opened.</summary>
    CannotOpen,

    /// <summary>It would have to be written to, and cannot be.</summary>
    CannotWrite,

    /// <summary>Its marker belongs to another folder that is present: one of the two is a copy, or a second address.</summary>
    KnownElsewhere,

    /// <summary>It is on a drive about which there is a question; <see cref="DriveRegistry.Questions"/> has it.</summary>
    DriveUnsure,

    /// <summary>The task has it already, as its original or as a destination.</summary>
    AlreadyUsed,

    /// <summary>The format of its drive cannot hold the largest file; <see cref="StoredBackup.TooLargeFor"/> names it.</summary>
    FileTooLarge,
}

/// <summary>The place that was made or found, or why there is none.</summary>
public sealed record PlaceChoice(Place? Place, PlaceRefusal? Refusal = null);

/// <summary>Knows the places, and says where each one is now (A-PLACE-1).</summary>
public sealed class PlaceRegistry(
    IStore store, IPlaceFolders folders, IFileMover mover, IDriveLetters letters, DriveRegistry drives,
    TimeProvider time)
{
    private readonly ConcurrentDictionary<Guid, PlaceFound> _last = [];
    private readonly Lock _saving = new();

    /// <summary>
    /// The place is there now, or not any more, or for another reason. It is told on the thread that found out, and
    /// <see cref="Last"/> then says the same.
    /// </summary>
    public event Action<Guid>? Changed;

    /// <summary>
    /// Makes the folder a place and marks it, or finds the place it already is. A folder that is refused is left as it was.
    /// </summary>
    public PlaceChoice Choose(string folder, TaskPurpose purpose, PlaceSide side)
    {
        // The folder is opened first, as it was given: that connects a letter Windows had only remembered.
        // On a drive that Windows has let go, nothing is opened.
        if (drives.IsHeld(folder) || !folders.Look(folder).CanBeRead)
        {
            return new PlaceChoice(null, PlaceRefusal.CannotOpen);
        }

        var (path, kind) = Locate(folder);
        var choice = kind == PlaceKind.Network ? Decide() : drives.Read(Decide);
        if (choice.Place is { } chosen)
        {
            Remember(chosen.Id, new PlaceFound(PlaceState.Present, path, chosen.LastSeenUtc));
        }

        return choice;

        PlaceChoice Decide() => ChooseAt(path, kind, purpose, side);
    }

    private PlaceChoice ChooseAt(string path, PlaceKind kind, TaskPurpose purpose, PlaceSide side)
    {
        if (drives.IsHeld(path))
        {
            return new PlaceChoice(null, PlaceRefusal.CannotOpen);
        }

        var on = kind == PlaceKind.Network ? null : On(path, drives.Look());
        if (on?.State == DriveState.Unsure)
        {
            return new PlaceChoice(null, PlaceRefusal.DriveUnsure);
        }

        var look = folders.Look(path);
        if (!look.CanBeRead || on?.State == DriveState.Unreadable)
        {
            return new PlaceChoice(null, PlaceRefusal.CannotOpen);
        }

        var mustWrite = side == PlaceSide.Destination || purpose == TaskPurpose.Same;
        var location = on?.Partition.PathBelow(path) ?? path;
        var places = store.GetPlaces();

        // A place without a marker is known by its path alone, and keeps its identity when it gets one.
        var known = look.MarkerId is { } found
            ? places.FirstOrDefault(p => p.Id == found)
            : places.FirstOrDefault(p => !p.HasMarker
                && (IsSame(p.Location, path) || (p.DriveId is { } d && d == on?.Drive?.Id && IsSame(p.Location, location))));
        if (look.MarkerId is not null && known is not null && Find(known).Path is { } other && !IsSame(other, path))
        {
            return new PlaceChoice(null, PlaceRefusal.KnownElsewhere);
        }

        if (mustWrite && !mover.CanWrite(path))
        {
            return new PlaceChoice(null, PlaceRefusal.CannotWrite);
        }

        // The drive is set up when nothing else is in the way, so that a refused folder leaves it as it was.
        var drive = on?.Drive;
        if (on is not null && drive is null && (drive = drives.SetUp(on.Partition, on.Partition.Name)) is null)
        {
            return new PlaceChoice(null, PlaceRefusal.CannotWrite);
        }

        var id = look.MarkerId ?? known?.Id ?? Guid.NewGuid();
        var hasMarker = look.MarkerId is not null || TryMark(path, id);
        if (mustWrite && !hasMarker)
        {
            return new PlaceChoice(null, PlaceRefusal.CannotWrite);
        }

        var name = known?.Name ?? (location.Length == 0 ? drive!.Name : NameOf(location));
        var place = new Place(
            id, name, drive is null ? kind : PlaceKind.Drive, location, time.GetUtcNow().UtcDateTime, hasMarker, drive?.Id);
        lock (_saving)
        {
            store.SavePlace(place);
        }

        return new PlaceChoice(place);
    }

    /// <summary>The path of the place for a run that starts now, or null when it is away.</summary>
    public string? Resolve(Guid placeId) => Look(placeId).Path;

    /// <summary>What the last look found, without looking again; null when there was none since the start.</summary>
    public PlaceFound? Last(Guid placeId) => _last.GetValueOrDefault(placeId);

    /// <summary>
    /// Looks where the place is now. That can take 22 seconds for one on a network, so it is not for the thread of
    /// the user interface.
    /// </summary>
    public PlaceFound Look(Guid placeId)
    {
        if (store.GetPlaces().FirstOrDefault(p => p.Id == placeId) is not { } stored)
        {
            return new PlaceFound(PlaceState.Away);
        }

        var (place, (state, path)) = stored.Kind == PlaceKind.Network ? Search() : drives.Read(Search);
        var lastSeen = stored.LastSeenUtc;

        // Also when it has just gone away: it was there until now, though nobody had a reason to look at it.
        if (state == PlaceState.Present || Last(placeId)?.State == PlaceState.Present)
        {
            lastSeen = time.GetUtcNow().UtcDateTime;
            Save(placeId, place != stored ? place : null, lastSeen.Value);
        }

        var found = new PlaceFound(state, path, lastSeen);
        Remember(placeId, found);
        return found;

        (Place? Place, (PlaceState State, string? Path) Found) Search() =>
            GiveDrive(stored) is { } on ? (on, Find(on)) : (null, (PlaceState.Away, null));
    }

    /// <summary>What to call the folder of the place: its path, with the name of the drive in place of a letter.</summary>
    public string Describe(Place place) =>
        store.GetDrives().FirstOrDefault(d => d.Id == place.DriveId) is not { } drive ? place.Location
            : place.Location.Length == 0 ? drive.Name
            : drive.Name + '\\' + place.Location;

    private (PlaceState State, string? Path) Find(Place place)
    {
        var path = place.Location;
        if (place.Kind == PlaceKind.Drive)
        {
            var (state, root) = place.DriveId is { } drive ? drives.Locate(drive) : (PlaceState.Away, null);
            if (root is null)
            {
                return (state, null);
            }

            path = root + place.Location;
        }

        var look = folders.Look(path);
        if (!look.CanBeRead)
        {
            return (look.Refusal, null);
        }

        var isPresent = place.HasMarker ? look.MarkerId == place.Id : !look.IsEmpty;
        return isPresent ? (PlaceState.Present, path) : (PlaceState.Away, null);
    }

    /// <summary>The place is read again, because a look can take long and its drive may have been replaced meanwhile.</summary>
    private void Save(Guid placeId, Place? changed, DateTime lastSeenUtc)
    {
        lock (_saving)
        {
            if ((changed ?? store.GetPlaces().FirstOrDefault(p => p.Id == placeId)) is { } place)
            {
                store.SavePlace(place with { LastSeenUtc = lastSeenUtc });
            }
        }
    }

    private void Remember(Guid placeId, PlaceFound found)
    {
        PlaceFound? before = null;
        _last.AddOrUpdate(placeId, found, (_, last) =>
        {
            before = last;
            return found;
        });
        if (before?.State != found.State)
        {
            Changed?.Invoke(placeId);
        }
    }

    /// <summary>
    /// Places were stored with the letter of their drive until drives were recognised. Such a place is looked for on
    /// every external drive, by its own marker, and from then on belongs to the drive it was found on (M-PLC-1.I1).
    /// Null when it is on a drive, but not certain on which.
    /// </summary>
    private Place? GiveDrive(Place place)
    {
        if (place.Kind != PlaceKind.Computer || place.Location is not [_, ':', '\\', ..])
        {
            return place;
        }

        var connected = drives.Look();
        if (drives.IsHeld(place.Location))
        {
            return null;
        }

        if (connected.Count == 0
            || (On(place.Location, connected) is null && folders.Look(place.Location[..3]).CanBeRead))
        {
            return place; // on a disk of the computer, or away
        }

        var below = place.Location[3..];
        if (!place.HasMarker
            || connected.Where(m => folders.Look(m.Partition.Root + below).MarkerId == place.Id).ToList() is not [var match]
            || match.State is DriveState.LeftAlone
            || (match.Drive ?? drives.SetUp(match.Partition, match.Partition.Name)) is not { } drive)
        {
            return null;
        }

        return place with { Kind = PlaceKind.Drive, Location = below, DriveId = drive.Id };
    }

    private static DriveMatch? On(string path, IReadOnlyList<DriveMatch> connected) =>
        connected.FirstOrDefault(m => m.Partition.PathBelow(path) is not null);

    private bool TryMark(string location, Guid id)
    {
        try
        {
            mover.WriteMarker(location, id);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The path of the folder, with the network address in place of a letter that stands for one (C3).</summary>
    private (string Location, PlaceKind Kind) Locate(string folder)
    {
        if (folder.StartsWith(NetworkPath.Start, StringComparison.Ordinal))
        {
            return (folder.TrimEnd('\\'), PlaceKind.Network);
        }

        if (folder is not [_, ':', '\\', ..])
        {
            return (Path.TrimEndingDirectorySeparator(folder), PlaceKind.Computer);
        }

        var letter = folder[..2];
        var below = folder[2..].TrimEnd('\\');
        if (letters.NetworkAddress(letter) is { } address && address.StartsWith(NetworkPath.Start, StringComparison.Ordinal))
        {
            return (address.TrimEnd('\\') + below, PlaceKind.Network);
        }

        return (
            letter + (below.Length == 0 ? "\\" : below),
            letters.IsNetwork(letter) ? PlaceKind.Network : PlaceKind.Computer);
    }

    private static string NameOf(string location)
    {
        var name = location[(location.LastIndexOfAny(['\\', '/']) + 1)..];
        return name.Length == 0 ? location : name;
    }

    private static bool IsSame(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
}
