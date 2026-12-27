namespace BackSync.Core;

/// <summary>
/// Tells the tasks of a folder that files in it were put back, so that each takes them for a new change (R-RST-002.C7),
/// though they may look like what the last run saw. To be used while no run works on the folder.
/// </summary>
internal sealed class RestoreMarks(IStore store, PlaceRegistry places, string root)
{
    /// <summary>Some drives keep times no more exactly than this.</summary>
    public static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(2);

    private readonly List<TaskSide> _sides =
    [
        .. from task in store.GetTasks()
           where task.Purpose != TaskPurpose.Checkpoint
           from link in task.Links
           from side in (IEnumerable<Side>)(task.Purpose == TaskPurpose.Same ? [Side.A, Side.B] : [Side.A])
           let folder = places.Look(side == Side.A ? task.SourceId : link.DestinationId).Path
           where folder is not null
           select new TaskSide(task, link.Id, side, folder),
    ];

    private readonly HashSet<Guid> _links = [];

    /// <summary>The links for which something has changed.</summary>
    public IReadOnlyCollection<Guid> Links => _links;

    /// <summary>To be called before the file gets its name: an end between the two then loses nothing.</summary>
    /// <returns>Takes the marks back, when the file did not get its name.</returns>
    public Action Mark(string path, long size, DateTime modifiedUtc, string hash)
    {
        List<(Guid Link, BaselineEntry Before)> changed = [];
        foreach (var side in _sides)
        {
            if (side.PathOf(root, path) is not { } inside)
            {
                continue;
            }

            var baseline = side.Baseline(store);
            var marked = new List<BaselineEntry>();
            if (baseline.GetValueOrDefault(inside) is { } known)
            {
                Add(known, side.Task.Purpose == TaskPurpose.Same ? Told(known, side.Side) with { BroughtBack = side.Side } : Told(known, side.Side));
            }

            if (side.Task.Purpose == TaskPurpose.Same)
            {
                foreach (var above in Paths.Above(inside).Where(p => p.Length > 0))
                {
                    if (baseline.GetValueOrDefault(above) is { } folder)
                    {
                        Add(folder, folder with { BroughtBack = side.Side });
                    }
                }
            }

            store.SaveBaseline(side.Link, marked);

            void Add(BaselineEntry before, BaselineEntry after)
            {
                if (before != after)
                {
                    changed.Add((side.Link, before));
                    marked.Add(after);
                    baseline[before.Path] = after;
                }
            }
        }

        return () =>
        {
            foreach (var (link, before) in changed)
            {
                store.SaveBaseline(link, [before]);
                _sides.Where(s => s.Link == link).ToList().ForEach(s => s.Baseline(store)[before.Path] = before);
            }
        };

        // When size and time are those of the last run, only the contents tell that it is another file.
        BaselineEntry Told(BaselineEntry known, Side side)
        {
            var (knownSize, knownTime) = side == Side.A ? (known.SizeA, known.TimeAUtc) : (known.SizeB, known.TimeBUtc);
            var isSame = string.Equals(known.Hash, hash, StringComparison.OrdinalIgnoreCase);
            var isHidden = knownSize == size && (knownTime - modifiedUtc).Duration() <= Tolerance && !isSame;
            var isUndone = knownSize == BaselineEntry.Changed && isSame;
            var now = isHidden ? BaselineEntry.Changed : isUndone ? size : knownSize;
            return side == Side.A ? known with { SizeA = now } : known with { SizeB = now };
        }
    }

    /// <summary>The file has its name now.</summary>
    public void Count(string path, bool isReplaced)
    {
        foreach (var side in _sides)
        {
            if (side.PathOf(root, path) is { } inside)
            {
                _links.Add(side.Link);
                side.Replaced += isReplaced && side.Baseline(store).ContainsKey(inside) ? 1 : 0;
            }
        }
    }

    /// <summary>Something else has changed at the path.</summary>
    public void Touch(string path) => Count(path, isReplaced: false);

    /// <summary>The tasks that will ask before they carry so many replaced files on (R-SAF-002).</summary>
    public IReadOnlyList<string> MayAsk() =>
        [.. _sides.Where(s => LargeChangeCheck.IsMany(s.Replaced, s.Baseline(store).Values.Count(e => !e.IsFolder))).Select(s => s.Task.Name).Distinct()];

    private sealed record TaskSide(SyncTask Task, Guid Link, Side Side, string Folder)
    {
        private Dictionary<string, BaselineEntry>? _baseline;

        public int Replaced { get; set; }

        public Dictionary<string, BaselineEntry> Baseline(IStore store) =>
            _baseline ??= store.GetBaseline(Link).ToDictionary(e => e.Path, PathNames.Comparer);

        /// <summary>The path as this side of the task has it; null when it is not in its folder.</summary>
        public string? PathOf(string root, string path) =>
            Partition.Below(Folder, Path.GetFullPath(Paths.Full(root, path)))?.Replace('\\', '/').Trim('/');
    }
}
