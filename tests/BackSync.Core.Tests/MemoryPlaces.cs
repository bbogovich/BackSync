using System.Text;

namespace BackSync.Core.Tests;

/// <summary>Places that exist only in memory, and a record of every write to them.</summary>
internal sealed class MemoryPlaces : IScanner, IFileMover, IPlaceFolders
{
    internal sealed record StoredFile(string Contents, DateTime ModifiedUtc);

    private readonly Dictionary<string, SortedDictionary<string, StoredFile?>> _places = [];

    /// <summary>The root of every write, in order.</summary>
    public List<string> WrittenRoots { get; } = [];

    /// <summary>Called before each copy, for tests that stop or fail a run.</summary>
    public Action<string>? BeforeCopy { get; set; }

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

    public void Remove(string root) => _places.Remove(root);

    public string Describe(string root)
    {
        var text = new StringBuilder();
        foreach (var (path, file) in this[root])
        {
            text.Append(path).Append('|').Append(file?.Contents).Append('|').Append(file?.ModifiedUtc.Ticks).Append('\n');
        }

        return text.ToString();
    }

    public ScanResult Scan(string root, CancellationToken cancellationToken) =>
        _places.TryGetValue(root, out var place)
            ? new ScanResult(
                true,
                [.. place.Select(p => new FileEntry(p.Key, p.Value is null, p.Value?.Contents.Length ?? 0, p.Value?.ModifiedUtc ?? default))],
                [])
            : ScanResult.Absent;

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

    public CopiedFile CopyFile(string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken)
    {
        BeforeCopy?.Invoke(path);
        cancellationToken.ThrowIfCancellationRequested();
        WrittenRoots.Add(toRoot);
        if (replace is null && this[toRoot].ContainsKey(path))
        {
            throw new IOException("The file exists.");
        }

        var file = this[fromRoot][path]!;
        this[toRoot][path] = file;
        return new CopiedFile(file.Contents.Length, file.ModifiedUtc, file.ModifiedUtc, "");
    }

    public void RemoveFile(string root, string path, SetAsideRule rule) => throw new NotSupportedException();

    public void DeleteLeftover(string root, string path) => throw new NotSupportedException();
}
