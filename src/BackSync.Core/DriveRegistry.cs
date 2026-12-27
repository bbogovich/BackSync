using System.Collections.Concurrent;

namespace BackSync.Core;

/// <summary>Knows the external drives, and says where each one is now (A-PLACE-1). It may be called from any thread.</summary>
public sealed class DriveRegistry(
    IStore store, IPartitions partitions, IPlaceFolders folders, IFileMover mover, TimeProvider time, HistoryLog? history = null)
{
    // Only for a drive that has neither a name nor a model; the user can give it a better one.
    private const string NoName = "USB drive";

    // Whether Windows still wants to remove an announced drive may never be told, for example when another program refuses.
    private static readonly TimeSpan HoldAnnounced = TimeSpan.FromSeconds(30);

    // Whoever reads an external drive does so with this lock, so that nothing is open on it while Windows lets go of it.
    private readonly Lock _lock = new();
    private readonly ConcurrentDictionary<string, HeldDrive> _held = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, bool> _released = [];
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

            var drive = Describe(id, partition, Unused(name, partition.Model), offSite);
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
        if (!CarryOut(question, answer, name, offSite))
        {
            return false;
        }

        history?.Add(new HistoryEntry(0, HistoryKind.DriveAnswer, default) { To = question.Drive.Name, Answer = answer.ToString() });
        return true;
    }

    private bool CarryOut(DriveQuestion question, DriveAnswer answer, string name, bool offSite)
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
            ForgetHeld();
            var matches = DriveRecognition.Recognise(
                [.. partitions.GetExternal([.. _held.Keys]).Select(p => (p, p.IsLocked ? new DriveMarkerLook(false) : folders.LookAtDrive(p.Root)))],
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

            _last = matches;
            foreach (var id in _released.Keys.Where(id => LocateIn(matches, id).State != PlaceState.Released))
            {
                _released.TryRemove(id, out _);
            }

            return matches;
        }
    }

    /// <summary>Reads something of an external drive, never while Windows lets go of one.</summary>
    internal T Read<T>(Func<T> read)
    {
        lock (_lock)
        {
            return read();
        }
    }

    /// <summary>
    /// Has Windows let go of these partitions while nobody reads them. When it has, they are left alone until they
    /// arrive again (R-PLC-004.C5); otherwise they are used as before.
    /// </summary>
    internal bool LetGo(IReadOnlyList<string> roots, Func<bool> release)
    {
        lock (_lock)
        {
            foreach (var root in roots)
            {
                _held[root] = new HeldDrive(EntryOf(root), null);
            }

            var isReleased = false;
            try
            {
                isReleased = release();
            }
            finally
            {
                if (!isReleased)
                {
                    foreach (var root in roots)
                    {
                        _held.TryRemove(root, out _);
                    }
                }
            }

            foreach (var match in _last.Where(m => isReleased && m.Drive is not null && _held.ContainsKey(m.Partition.Root)))
            {
                _released[match.Drive!.Id] = true;
            }

            return isReleased;
        }
    }

    /// <summary>Windows is about to remove the drive: it is not touched until it is gone, or for 30 seconds.</summary>
    internal void Hold(string root) => _held[root] = new HeldDrive(EntryOf(root), time.GetUtcNow() + HoldAnnounced);

    /// <summary>Windows does not remove the drive after all.</summary>
    internal void UseAgain(string root)
    {
        if (_held.TryGetValue(root, out var held) && held.Until is not null)
        {
            _held.TryRemove(root, out _);
        }
    }

    /// <summary>Whether the folder is on a drive that must not be touched now.</summary>
    internal bool IsHeld(string folder) => _held.Keys.Any(root => Partition.Below(root, folder) is not null);

    /// <summary>Whether it is still open what becomes of a drive that Windows wanted to remove.</summary>
    internal bool IsWaiting => _held.Values.Any(h => h.Until is not null);

    /// <summary>Waits until a look that is under way is over, but not longer than this.</summary>
    internal void WaitForLook(TimeSpan limit)
    {
        if (_lock.TryEnter(limit > TimeSpan.Zero ? limit : TimeSpan.Zero))
        {
            _lock.Exit();
        }
    }

    /// <summary>A drive that is gone, or was connected again, is not held any more, even when it got the same letter.</summary>
    private void ForgetHeld()
    {
        if (_held.IsEmpty)
        {
            return;
        }

        var mounted = partitions.GetMounted();
        foreach (var (root, held) in _held)
        {
            if (held.Entry is null || !mounted.Contains(held.Entry) || held.Until <= time.GetUtcNow())
            {
                _held.TryRemove(root, out _);
            }
        }
    }

    private string? EntryOf(string root) =>
        partitions.GetMounted().FirstOrDefault(m => m.StartsWith(root, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A locked drive shows nothing but the serial number of the device. That is enough to say that it is locked, and
    /// nothing else is done with it: when it is unlocked it is recognised like any other.
    /// </summary>
    private (PlaceState State, string? Root) LocateIn(IReadOnlyList<DriveMatch> connected, Guid driveId)
    {
        if (connected.FirstOrDefault(m => m.Drive?.Id == driveId && !_held.ContainsKey(m.Partition.Root)) is { } match)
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
        return (isLocked ? PlaceState.Locked : _released.ContainsKey(driveId) ? PlaceState.Released : PlaceState.Away, null);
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
    /// <param name="model">What to call it when it has no name.</param>
    internal string Unused(string name, string? model = null)
    {
        name = new[] { name.Trim(), model, NoName }.First(n => !string.IsNullOrEmpty(n))!;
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

    /// <param name="Entry">What <see cref="IPartitions.GetMounted"/> said of it; when it says something else, it has gone.</param>
    /// <param name="Until">For a removal that was only announced.</param>
    private sealed record HeldDrive(string? Entry, DateTimeOffset? Until);
}
