namespace BackSync.Core;

/// <summary>Knows the external drives, and says where each one is now (A-PLACE-1). It may be called from any thread.</summary>
public sealed class DriveRegistry(
    IStore store, IPartitions partitions, IPlaceFolders folders, IFileMover mover, TimeProvider time)
{
    // Only for a drive that has neither a name nor a model; the user can give it a better one.
    private const string NoName = "USB drive";

    private readonly Lock _lock = new();
    private volatile IReadOnlyList<DriveMatch> _last = [];

    /// <summary>What only the user can tell about the drives that are connected now.</summary>
    public IReadOnlyList<DriveQuestion> Questions() =>
        [.. Look().Select(m => m.Question).OfType<DriveQuestion>().DistinctBy(q => (q.Key, q.Kind == DriveQuestionKind.Twins ? "" : q.Partitions[0].Root))];

    /// <summary>
    /// Makes the drive known and marks it, or returns the known drive that it is. Null when only the user can tell
    /// what it is, or when BackSync could not recognise it later.
    /// </summary>
    public Drive? SetUp(Partition partition, string name, bool offSite = false)
    {
        lock (_lock)
        {
            var all = Look();
            if (all.FirstOrDefault(m => m.Partition == partition) is not { } match)
            {
                return null;
            }

            if (match.State is not (DriveState.Unknown or DriveState.LeftAlone))
            {
                return match.Drive;
            }

            // The marker of a BackSync that is not this one is kept, unless it belongs to two drives or to a known one.
            var isOwn = match.MarkerId is { } found && all.Count(m => m.MarkerId == found) == 1
                && store.GetDrives().All(d => d.Id != found);
            var id = isOwn ? match.MarkerId!.Value : Guid.NewGuid();
            var isMarked = isOwn || TryMark(partition.Root, id);
            if (partition.Serial.Length == 0 || (!isMarked && string.IsNullOrEmpty(partition.HardwareSerial)))
            {
                return null;
            }

            var drive = Describe(id, partition, Unused(name, partition), offSite);
            store.SaveDrive(drive);
            return drive;
        }
    }

    /// <summary>
    /// Carries out what the user said. False when it could not be done, or when the question is not open any more;
    /// if one still is, <see cref="Questions"/> has it.
    /// </summary>
    public bool Answer(DriveQuestion question, DriveAnswer answer, string name, bool offSite)
    {
        lock (_lock)
        {
            // Meanwhile another drive may have got the letter.
            if (question.Kind == DriveQuestionKind.Twins
                || Questions().FirstOrDefault(q => q.Key == question.Key && q.Partitions[0] == question.Partitions[0]) is not { } open)
            {
                return false;
            }

            if (answer == DriveAnswer.SomethingElse)
            {
                store.LeaveAlone(open.Evidence);
                return true;
            }

            if (open.IsElsewhere)
            {
                return false;
            }

            var partition = open.Partitions[0];
            name = name.Trim() is { Length: > 0 } given ? given : open.Drive.Name;
            if (answer == DriveAnswer.Replacement)
            {
                return Replace(open.Drive, Describe(Guid.NewGuid(), partition, name, offSite), partition.Root);
            }

            if (!open.MarkerMatches && !TryMark(partition.Root, open.Drive.Id))
            {
                return false;
            }

            store.SaveDrive(Describe(open.Drive.Id, partition, name, offSite));
            return true;
        }
    }

    /// <summary>The root of the drive, or null when it is away or not certain to be it.</summary>
    public string? Find(Guid driveId) => Locate(driveId).Root;

    /// <summary>The root of the drive, or why it cannot be used now.</summary>
    internal (PlaceState State, string? Root) Locate(Guid driveId) => LocateIn(Look(), driveId);

    /// <summary>What the last look found, without asking the disks again.</summary>
    internal (PlaceState State, string? Root) Last(Guid driveId) => LocateIn(_last, driveId);

    /// <summary>
    /// What each connected partition is. A drive that is recognised without its marker gets it again (C3).
    /// </summary>
    internal IReadOnlyList<DriveMatch> Look()
    {
        lock (_lock)
        {
            var matches = DriveRecognition.Recognise(
                [.. partitions.GetExternal().Select(p => (p, p.IsLocked ? new DriveMarkerLook(false) : folders.LookAtDrive(p.Root)))],
                store.GetDrives(), store.GetLeftAlone());
            foreach (var match in matches)
            {
                if (match.Drive is not { } drive)
                {
                    continue;
                }

                if (match.MarkerId is null)
                {
                    TryMark(match.Partition.Root, drive.Id); // when it is write-protected, it is recognised without
                }

                var seen = drive with { PartitionName = match.Partition.Name, LastLetter = match.Partition.Root };
                if (seen != drive)
                {
                    store.SaveDrive(seen);
                }
            }

            return _last = matches;
        }
    }

    /// <summary>
    /// A locked drive shows nothing but the serial number of the device. That is enough to say that it is locked, and
    /// nothing else is done with it: when it is unlocked it is recognised like any other.
    /// </summary>
    private (PlaceState State, string? Root) LocateIn(IReadOnlyList<DriveMatch> connected, Guid driveId)
    {
        if (connected.FirstOrDefault(m => m.Drive?.Id == driveId) is { } match)
        {
            return (PlaceState.Present, match.Partition.Root);
        }

        if (connected.Any(m => m.Question?.Drive.Id == driveId))
        {
            return (PlaceState.Unsure, null);
        }

        var serial = store.GetDrives().FirstOrDefault(d => d.Id == driveId)?.HardwareSerial;
        var isLocked = !string.IsNullOrEmpty(serial)
            && connected.Any(m => m.State == DriveState.Locked && m.Partition.HardwareSerial == serial);
        return (isLocked ? PlaceState.Locked : PlaceState.Away, null);
    }

    /// <summary>
    /// Puts the new drive in the place of the old one. The folders of the backups are made on it first, because a
    /// place without its marker is away; an original is not, so that an empty one is never taken for the real one.
    /// </summary>
    private bool Replace(Drive old, Drive drive, string root)
    {
        var destinations = store.GetTasks().SelectMany(t => t.Links).Select(l => l.DestinationId).ToHashSet();
        var places = store.GetPlaces().Where(p => p.DriveId == old.Id && destinations.Contains(p.Id)).ToList();
        if (places.Any(p => folders.Look(root + p.Location).MarkerId is { } other && other != p.Id))
        {
            return false;
        }

        try
        {
            foreach (var place in places)
            {
                mover.CreateFolder(root + place.Location, "");
                mover.WriteMarker(root + place.Location, place.Id);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        // The marker comes last: if that is cut off, the serial numbers lead to a question about the new drive.
        store.ReplaceDrive(old.Id, drive, time.GetUtcNow().UtcDateTime);
        return TryMark(root, drive.Id);
    }

    private static Drive Describe(Guid id, Partition partition, string name, bool offSite) => new(
        id, name, partition.Name, partition.Serial, partition.HardwareSerial, partition.Model, partition.Format,
        partition.Size, offSite, partition.Root);

    /// <summary>The name with a number behind it when another drive has it already.</summary>
    private string Unused(string name, Partition partition)
    {
        name = new[] { name.Trim(), partition.Model, NoName }.First(n => !string.IsNullOrEmpty(n))!;
        var used = store.GetDrives().Select(d => d.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        return Enumerable.Range(1, used.Count + 1).Select(n => n == 1 ? name : $"{name} ({n})").First(n => !used.Contains(n));
    }

    private bool TryMark(string root, Guid id)
    {
        try
        {
            mover.WriteDriveMarker(root, id);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
