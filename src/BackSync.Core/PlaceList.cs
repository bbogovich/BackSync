namespace BackSync.Core;

/// <summary>A drive or a network place that BackSync knows, as it was found last (SCR-PLACE-01.E1, E2).</summary>
/// <param name="LastSeenUtc">When one of its folders was there last; null when none ever was, or there is none.</param>
/// <param name="UsedBy">The names of the tasks that use it.</param>
public sealed record PlaceCard(string Name, PlaceState State, DateTime? LastSeenUtc, IReadOnlyList<string> UsedBy)
{
    /// <summary>Null for a network place.</summary>
    public Drive? Drive { get; init; }

    /// <summary>The id of a network place; null for a drive.</summary>
    public Guid? NetworkId { get; init; }

    /// <summary>Null when the drive is not there, and for a network place.</summary>
    public DriveRoom? Room { get; init; }

    /// <summary>The address of a network place, or its letter when other software connects it.</summary>
    public string? Address { get; init; }
}

/// <summary>Lists the drives and network places. It does not look for them: that is what the watcher does.</summary>
public sealed class PlaceList(IStore store, DriveRegistry drives, PlaceRegistry places, IDriveRoom room)
{
    /// <summary>Drives first, then network places. The room is asked of the disk, so it can take a moment.</summary>
    public IReadOnlyList<PlaceCard> Read()
    {
        var known = store.GetPlaces();
        var tasks = store.GetTasks();
        return
        [
            .. store.GetDrives().OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).Select(OfDrive),
            .. known.Where(p => p.Kind == PlaceKind.Network).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).Select(OfNetwork),
        ];

        PlaceCard OfDrive(Drive drive)
        {
            var folders = known.Where(p => p.DriveId == drive.Id).ToList();
            var (state, free) = drives.Read(() =>
            {
                var (found, root) = drives.Last(drive.Id);
                return (found, root is null ? null : room.RoomOn(root));
            });
            return new PlaceCard(drive.Name, state, folders.Max(p => p.LastSeenUtc), UsersOf(folders))
            {
                Drive = drive, Room = free,
            };
        }

        PlaceCard OfNetwork(Place place) =>
            new(place.Name, places.Last(place.Id)?.State ?? PlaceState.Away, place.LastSeenUtc, UsersOf([place]))
            {
                NetworkId = place.Id, Address = place.Location,
            };

        IReadOnlyList<string> UsersOf(IReadOnlyList<Place> used)
        {
            var ids = used.Select(p => p.Id).ToHashSet();
            return [.. tasks.Where(t => ids.Contains(t.SourceId) || t.Links.Any(l => ids.Contains(l.DestinationId))).Select(t => t.Name)];
        }
    }
}
