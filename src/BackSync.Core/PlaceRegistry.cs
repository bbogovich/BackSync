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
}

/// <summary>The place that was made or found, or why there is none.</summary>
public sealed record PlaceChoice(Place? Place, PlaceRefusal? Refusal = null);

/// <summary>Knows the places, and says where each one is now (A-PLACE-1).</summary>
public sealed class PlaceRegistry(
    IStore store, IPlaceFolders folders, IFileMover mover, IDriveLetters letters, TimeProvider time)
{
    private const string NetworkStart = @"\\";

    /// <summary>
    /// Makes the folder a place and marks it, or finds the place it already is. A folder that is refused is left as it was.
    /// </summary>
    public PlaceChoice Choose(string folder, TaskPurpose purpose, PlaceSide side)
    {
        // The folder is opened first, as it was given: that connects a letter Windows had only remembered.
        if (!folders.Look(folder).CanBeRead)
        {
            return new PlaceChoice(null, PlaceRefusal.CannotOpen);
        }

        var (location, kind) = Locate(folder);
        var look = folders.Look(location);
        if (!look.CanBeRead)
        {
            return new PlaceChoice(null, PlaceRefusal.CannotOpen);
        }

        var mustWrite = side == PlaceSide.Destination || purpose == TaskPurpose.Same;
        var places = store.GetPlaces();
        Place? known;
        Guid id;
        var hasMarker = true;
        if (look.MarkerId is { } found)
        {
            id = found;
            known = places.FirstOrDefault(p => p.Id == found);
            if (known is not null && !IsSame(known.Location, location) && Find(known) is not null)
            {
                return new PlaceChoice(null, PlaceRefusal.KnownElsewhere);
            }

            if (mustWrite && !mover.CanWrite(location))
            {
                return new PlaceChoice(null, PlaceRefusal.CannotWrite);
            }
        }
        else
        {
            // A place without a marker is known by its path alone, and keeps its identity when it gets one.
            known = places.FirstOrDefault(p => !p.HasMarker && IsSame(p.Location, location));
            id = known?.Id ?? Guid.NewGuid();
            hasMarker = TryMark(location, id);
            if (mustWrite && !hasMarker)
            {
                return new PlaceChoice(null, PlaceRefusal.CannotWrite);
            }
        }

        var place = new Place(id, known?.Name ?? NameOf(location), kind, location, time.GetUtcNow().UtcDateTime, hasMarker);
        store.SavePlace(place);
        return new PlaceChoice(place);
    }

    /// <summary>The path of the place for a run that starts now, or null when it is away.</summary>
    public string? Resolve(Guid placeId)
    {
        if (store.GetPlaces().FirstOrDefault(p => p.Id == placeId) is not { } place || Find(place) is not { } folder)
        {
            return null;
        }

        store.SavePlace(place with { LastSeenUtc = time.GetUtcNow().UtcDateTime });
        return folder;
    }

    private string? Find(Place place)
    {
        var look = folders.Look(place.Location);
        var isPresent = look.CanBeRead && (place.HasMarker ? look.MarkerId == place.Id : !look.IsEmpty);
        return isPresent ? place.Location : null;
    }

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

    /// <summary>The path to remember, with the network address in place of a letter that stands for one (C3).</summary>
    private (string Location, PlaceKind Kind) Locate(string folder)
    {
        if (folder.StartsWith(NetworkStart, StringComparison.Ordinal))
        {
            return (folder.TrimEnd('\\'), PlaceKind.Network);
        }

        if (folder is not [_, ':', '\\', ..])
        {
            return (Path.TrimEndingDirectorySeparator(folder), PlaceKind.Computer);
        }

        var letter = folder[..2];
        var below = folder[2..].TrimEnd('\\');
        if (letters.NetworkAddress(letter) is { } address && address.StartsWith(NetworkStart, StringComparison.Ordinal))
        {
            return (address.TrimEnd('\\') + below, PlaceKind.Network);
        }

        // An external drive counts as a part of the computer until drives are recognised (R-PLC-002).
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
