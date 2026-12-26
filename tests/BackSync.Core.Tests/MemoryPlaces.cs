using System.Text;

namespace BackSync.Core.Tests;

/// <summary>Places that exist only in memory, and a record of every write to them.</summary>
internal sealed class MemoryPlaces : IScanner, IFileMover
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

    public void CopyFile(string fromRoot, string toRoot, string path, bool replace, CancellationToken cancellationToken)
    {
        BeforeCopy?.Invoke(path);
        cancellationToken.ThrowIfCancellationRequested();
        WrittenRoots.Add(toRoot);
        if (!replace && this[toRoot].ContainsKey(path))
        {
            throw new IOException("The file exists.");
        }

        this[toRoot][path] = this[fromRoot][path];
    }
}
