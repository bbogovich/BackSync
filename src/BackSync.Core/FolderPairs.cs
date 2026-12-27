namespace BackSync.Core;

/// <summary>Why a task cannot work with a folder.</summary>
/// <param name="Side">Which folder of the task it is about.</param>
/// <param name="Task">The name of the other task that is in the way.</param>
/// <param name="Suggestion">A folder to take instead; it need not exist yet.</param>
public sealed record FolderRefusal(
    PlaceRefusal Reason, PlaceSide Side = PlaceSide.Destination, string? Task = null, string? Suggestion = null);

/// <summary>
/// Tells which folders cannot work together (R-SAF-003). Folders are compared by what the <see cref="PlaceRegistry"/>
/// knows them by: the drive, the network address and the markers. It can take as long as opening them does, so it is
/// not for the thread of the user interface. Nothing is written.
/// </summary>
public sealed class FolderPairs(IStore store, PlaceRegistry places)
{
    private const string AnyName = "BackSync";

    private enum Relation
    {
        Apart,
        Same,
        Nested,
    }

    /// <summary>Judges a task that is not stored yet; null when it can work.</summary>
    /// <remarks>
    /// Two folders without a marker cannot be told to be one when their addresses differ. Ask again when the original
    /// has been chosen, and so has its marker, before the destination gets one.
    /// </remarks>
    /// <param name="others">The other destinations of the task, which have been judged themselves.</param>
    /// <param name="isNew">The destinations need not be there yet: BackSync is going to make them.</param>
    public FolderRefusal? Check(
        string name, TaskPurpose purpose, string original, string destination, IReadOnlyList<string>? others = null, bool isNew = false)
    {
        var (source, refusal) = places.Spot(original);
        return source is null
            ? new FolderRefusal(refusal!.Value, PlaceSide.Source)
            : Check(
                name, purpose, new Folder(places, source),
                [.. (others ?? []).Select(o => places.SpotNew(o).Spot).OfType<FolderSpot>().Select(s => new Folder(places, s))],
                destination, store.GetTasks(), isNew);
    }

    /// <summary>Judges one more destination for a stored task; null when it can work.</summary>
    /// <param name="isNew">The destination need not be there yet: BackSync is going to make it.</param>
    public FolderRefusal? Check(SyncTask task, string destination, bool isNew = false)
    {
        var known = KnownFolders();
        return Check(
            task.Name, task.Purpose, known[task.SourceId], [.. task.Links.Select(l => known[l.DestinationId])], destination,
            [.. store.GetTasks().Where(t => t.Id != task.Id)], isNew);
    }

    /// <summary>
    /// Judges a task whose places are stored, though it is not; null when it can work. A place that is away is known by
    /// what is stored about it, and no folder is opened for that.
    /// </summary>
    /// <param name="found">Where the places are that the user has just shown.</param>
    internal FolderRefusal? Check(SyncTask task, IReadOnlyDictionary<Guid, string> found)
    {
        var known = store.GetPlaces().ToDictionary(p => p.Id);
        var source = FolderOf(task.SourceId);
        var tasks = store.GetTasks().Where(t => t.Id != task.Id).ToList();
        var others = new List<Folder> { source };
        foreach (var link in task.Links)
        {
            var target = FolderOf(link.DestinationId);
            var refusal = Related(target, others)
                ?? (IsWhole(known[link.DestinationId]) ? new FolderRefusal(PlaceRefusal.WholeDrive) : null)
                ?? InTheWay(task.Purpose, source, target, tasks);
            if (refusal is not null)
            {
                return refusal;
            }

            others.Add(target);
        }

        return null;

        Folder FolderOf(Guid id) =>
            found.TryGetValue(id, out var path) && places.Spot(path).Spot is { } spot ? new Folder(places, spot) : new Folder(places, known[id]);

        static bool IsWhole(Place place) => place.Kind switch
        {
            PlaceKind.Drive => place.Location.Length == 0,
            PlaceKind.Network => PathNames.Comparer.Equals(NetworkPath.ShareOf(place.Location), place.Location),
            _ => place.Location.TrimEnd('\\', '/') is "" or [_, ':'],
        };
    }

    private FolderRefusal? Check(
        string name, TaskPurpose purpose, Folder source, IReadOnlyList<Folder> others, string destination, IReadOnlyList<SyncTask> tasks,
        bool isNew = false)
    {
        var (spot, refusal) = isNew ? places.SpotNew(destination) : places.Spot(destination);
        if (spot is null)
        {
            return new FolderRefusal(refusal!.Value);
        }

        var target = new Folder(places, spot);
        if (Related(target, others.Prepend(source)) is { } related)
        {
            return related;
        }

        if (spot.IsWhole)
        {
            var folder = WindowsNames.Find(name) is null && !name.Contains('/', StringComparison.Ordinal) && name.Length > 0 ? name : AnyName;
            var separator = destination.Contains('\\', StringComparison.Ordinal) ? '\\' : '/';
            return new FolderRefusal(
                PlaceRefusal.WholeDrive, Suggestion: destination.TrimEnd('\\', '/') + separator + folder);
        }

        return InTheWay(purpose, source, target, tasks);
    }

    /// <summary>The destination is another folder of the task, or one of the two is in the other.</summary>
    private static FolderRefusal? Related(Folder target, IEnumerable<Folder> others) =>
        others.Select(target.To).Order().FirstOrDefault(r => r != Relation.Apart) switch
        {
            Relation.Same => new FolderRefusal(PlaceRefusal.AlreadyUsed),
            Relation.Nested => new FolderRefusal(PlaceRefusal.Overlaps),
            _ => null,
        };

    /// <summary>What other tasks do with the two folders already.</summary>
    private FolderRefusal? InTheWay(TaskPurpose purpose, Folder source, Folder target, IReadOnlyList<SyncTask> tasks)
    {
        var known = KnownFolders();
        var steps = tasks.SelectMany(t => t.Links.Select(l => (Task: t, From: known[t.SourceId], To: known[l.DestinationId]))).ToList();

        // A backup makes its destination like its original, so nothing else may write there, whichever was there first.
        foreach (var (task, from, to) in steps)
        {
            if ((purpose == TaskPurpose.Backup || task.Purpose == TaskPurpose.Backup)
                && (target.Meets(to) || (task.Purpose == TaskPurpose.Same && target.Meets(from))))
            {
                return new FolderRefusal(PlaceRefusal.UsedByTask, Task: task.Name);
            }

            if (purpose == TaskPurpose.Same && task.Purpose == TaskPurpose.Backup && source.Meets(to))
            {
                return new FolderRefusal(PlaceRefusal.UsedByTask, PlaceSide.Source, task.Name);
            }
        }

        var back = FirstOnTheWay(target, source) ?? (purpose == TaskPurpose.Same ? FirstOnTheWay(source, target) : null);
        return back is null ? null : new FolderRefusal(PlaceRefusal.Circle, Task: back.Name);

        // Follows a change from folder to folder, and returns the first task that carries it when it arrives.
        SyncTask? FirstOnTheWay(Folder start, Folder end)
        {
            var reached = new Queue<(Folder At, SyncTask? First)>([(start, null)]);
            var left = steps.Concat(steps.Where(s => s.Task.Purpose == TaskPurpose.Same).Select(s => (s.Task, From: s.To, To: s.From))).ToList();
            while (reached.TryDequeue(out var here))
            {
                foreach (var step in left.Where(s => here.At.Meets(s.From)).ToList())
                {
                    left.Remove(step);
                    var first = here.First ?? step.Task;
                    if (step.To.Meets(end))
                    {
                        return first;
                    }

                    reached.Enqueue((step.To, first));
                }
            }

            return null;
        }
    }

    private Dictionary<Guid, Folder> KnownFolders() => store.GetPlaces().ToDictionary(p => p.Id, p => new Folder(places, p));

    /// <summary>A folder that was given now, or that of a known place, which may be away.</summary>
    private sealed class Folder
    {
        private readonly PlaceRegistry _places;
        private readonly Dictionary<Folder, Relation> _found = [];
        private readonly FolderSpot? _spot;
        private readonly Place? _place;
        private readonly Guid? _id;
        private readonly Guid? _drive;
        private readonly string _location;

        public Folder(PlaceRegistry places, FolderSpot spot)
        {
            (_places, _spot, _id, _drive) = (places, spot, spot.MarkerId, spot.DriveId);
            _location = Comparable(spot.Location);
        }

        public Folder(PlaceRegistry places, Place place)
        {
            (_places, _place, _id, _drive) = (places, place, place.Id, place.DriveId);
            _location = Comparable(place.Location);
        }

        public bool Meets(Folder other) => To(other) != Relation.Apart;

        /// <summary>Remembered, because folders on a network may have to be opened for it.</summary>
        public Relation To(Folder other)
        {
            if (!_found.TryGetValue(other, out var relation))
            {
                _found[other] = relation = Compare(other);
            }

            return relation;
        }

        private Relation Compare(Folder other)
        {
            if (_id is not null && _id == other._id)
            {
                return Relation.Same;
            }

            if (_drive == other._drive)
            {
                var below = Partition.Below(_location, other._location) ?? Partition.Below(other._location, _location);
                if (below is not null)
                {
                    return below.Length == 0 ? Relation.Same : Relation.Nested;
                }
            }

            return IsIn(other) || other.IsIn(this) ? Relation.Nested : Relation.Apart;
        }

        private bool IsIn(Folder other) =>
            (other._id is { } id && _spot?.Above.Contains(id) == true)
            || (_place is not null && other._spot is not null && _places.IsIn(_place, other._spot));

        /// <summary>The root of a drive is stored as nothing, and must be above every folder of the drive.</summary>
        private string Comparable(string location) => (_drive is null ? "" : "\\") + PathNames.Key(location);
    }
}
