using System.Text;

namespace BackSync.Core.Tests;

/// <summary>Places that exist only in memory, and a record of every write to them.</summary>
internal sealed class MemoryPlaces : IScanner, IFileMover, IPlaceFolders
{
    /// <param name="Size">For a file that is too large to be made in a test; otherwise it is as long as its contents.</param>
    internal sealed record StoredFile(string Contents, DateTime ModifiedUtc, long? Size = null);

    private readonly Dictionary<string, SortedDictionary<string, StoredFile?>> _places = [];

    /// <inheritdoc/>
    public LeaveOutRules LeaveOut { get; set; } = LeaveOutRules.Standard;

    /// <summary>The root of every write, in order.</summary>
    public List<string> WrittenRoots { get; } = [];

    /// <summary>Called before each copy, for tests that stop or fail a run.</summary>
    public Action<string>? BeforeCopy { get; set; }

    /// <summary>What was replaced or removed and set aside, for each place.</summary>
    public List<(string Root, string Path, StoredFile File)> Aside { get; } = [];

    /// <summary>How each file that was replaced or removed was to be set aside.</summary>
    public List<SetAsideRule?> Rules { get; } = [];

    /// <summary>The files whose contents were compared.</summary>
    public List<(string Root, string Path)> Read { get; } = [];

    /// <summary>Paths that each scan of a place reports as skipped and does not list, with what is below them.</summary>
    public Dictionary<string, HashSet<string>> OnlineOnly { get; } = [];

    /// <summary>The contents of a place; a folder has the value null.</summary>
    public SortedDictionary<string, StoredFile?> this[string root]
    {
        get
        {
            if (!_places.TryGetValue(root, out var place))
            {
                _places[root] = place = new SortedDictionary<string, StoredFile?>(StringComparer.OrdinalIgnoreCase);
            }

            return place;
        }
    }

    /// <summary>The placeId in the marker of each place that has one.</summary>
    public Dictionary<string, Guid> Markers { get; } = [];

    /// <summary>The places that refuse every write.</summary>
    public HashSet<string> ReadOnly { get; } = [];

    /// <summary>Like a real file system, it takes a path with or without the last separator.</summary>
    public FolderLook Look(string folder)
    {
        var root = folder.Length > 3 ? folder.TrimEnd('\\') : folder;
        return _places.TryGetValue(root, out var place)
            ? new FolderLook(true, place.Count == 0, Markers.TryGetValue(root, out var id) ? id : null)
            : new FolderLook(false);
    }

    public bool CanWrite(string root) => _places.ContainsKey(root) && !ReadOnly.Contains(root);

    public void WriteMarker(string root, Guid placeId)
    {
        if (!CanWrite(root))
        {
            throw new UnauthorizedAccessException();
        }

        WrittenRoots.Add(root);
        Markers[root] = placeId;
    }

    public void RemoveMarker(string root, Guid placeId)
    {
        if (Markers.GetValueOrDefault(root) == placeId)
        {
            Markers.Remove(root);
        }
    }

    public void Remove(string root) => _places.Remove(root);

    /// <summary>The driveId in the marker at the root of each drive that has one.</summary>
    public Dictionary<string, Guid> DriveMarkers { get; } = [];

    /// <summary>The drives whose marker cannot be read now.</summary>
    public HashSet<string> Unreadable { get; } = [];

    public DriveMarkerLook LookAtDrive(string root) =>
        new(!Unreadable.Contains(root), DriveMarkers.TryGetValue(root, out var id) ? id : null);

    public void WriteDriveMarker(string root, Guid driveId)
    {
        if (ReadOnly.Contains(root))
        {
            throw new UnauthorizedAccessException();
        }

        WrittenRoots.Add(root);
        DriveMarkers[root] = driveId;
    }

    /// <summary>Gives everything on a drive its new path, as when it gets another letter.</summary>
    public void MoveDrive(string from, string to)
    {
        Rename(_places);
        Rename(Markers);
        Rename(DriveMarkers);

        void Rename<T>(Dictionary<string, T> all)
        {
            foreach (var (path, value) in all.Where(p => p.Key.StartsWith(from, StringComparison.Ordinal)).ToList())
            {
                all.Remove(path);
                all[to + path[from.Length..]] = value;
            }
        }
    }

    public string Describe(string root)
    {
        var text = new StringBuilder();
        foreach (var (path, file) in this[root])
        {
            text.Append(path).Append('|').Append(file?.Contents).Append('|').Append(file?.ModifiedUtc.Ticks).Append('\n');
        }

        return text.ToString();
    }

    public ScanResult Scan(string root, CancellationToken cancellationToken)
    {
        if (!_places.TryGetValue(root, out var place))
        {
            return ScanResult.Absent;
        }

        var skipped = OnlineOnly.GetValueOrDefault(root, []);
        return new ScanResult(
            true,
            [.. place.Where(p => !skipped.Contains(p.Key)).Select(p => Entry(p.Key, p.Value))],
            [.. skipped.Where(place.ContainsKey).Select(p => new SkippedPath(p, SkipReason.OnlineOnly))]);
    }

    public FileEntry? Find(string root, string path) =>
        !_places.TryGetValue(root, out var place) || !place.TryGetValue(path, out var file) ? null
        : OnlineOnly.GetValueOrDefault(root, []).Contains(path) ? Entry(path, file) with { Attributes = FileAttributes.Offline }
        : Entry(path, file);

    public bool IsPresent(string root) => _places.ContainsKey(root);

    private static FileEntry Entry(string path, StoredFile? file) =>
        new(path, file is null, file?.Size ?? file?.Contents.Length ?? 0, file?.ModifiedUtc ?? default);

    public void CreateFolder(string root, string path)
    {
        WrittenRoots.Add(root);
        if (path.Length > 0)
        {
            this[root][path] = null;
        }
        else
        {
            _ = this[root];
        }
    }

    public CopiedFile CopyFile(string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken, string? target = null, Action<long>? copied = null)
    {
        target ??= path;
        BeforeCopy?.Invoke(path);
        cancellationToken.ThrowIfCancellationRequested();
        if (!_places.ContainsKey(fromRoot) || !_places.ContainsKey(toRoot))
        {
            throw new DirectoryNotFoundException();
        }

        WrittenRoots.Add(toRoot);
        if (replace is null && this[toRoot].ContainsKey(target))
        {
            throw new IOException("The file exists.");
        }

        var file = this[fromRoot][path]!;
        if (this[toRoot].TryGetValue(target, out var old))
        {
            Aside.Add((toRoot, target, old!));
            Rules.Add(replace);
        }

        this[toRoot][target] = file;
        return new CopiedFile(file.Size ?? file.Contents.Length, file.ModifiedUtc, file.ModifiedUtc, "");
    }

    public void RemoveFile(string root, string path, SetAsideRule rule)
    {
        WrittenRoots.Add(root);
        Aside.Add((root, path, this[root][path]!));
        Rules.Add(rule);
        this[root].Remove(path);
    }

    public void RemoveFolder(string root, string path)
    {
        if (path.Length == 0)
        {
            Remove(root);
            return;
        }

        WrittenRoots.Add(root);
        if (this[root].Keys.Any(k => k.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)))
        {
            throw new IOException("The folder is not empty.");
        }

        this[root].Remove(path);
    }

    public DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc)
    {
        WrittenRoots.Add(root);
        if (!isFolder)
        {
            this[root][path] = this[root][path]! with { ModifiedUtc = modifiedUtc };
        }

        return modifiedUtc;
    }

    public string Hash(string root, string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Read.Add((root, path));
        return this[root][path]!.Contents;
    }

    public void DeleteLeftover(string root, string path) => throw new NotSupportedException();
}
