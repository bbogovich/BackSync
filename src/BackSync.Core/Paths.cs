namespace BackSync.Core;

/// <summary>Paths of a place, and its hidden folder.</summary>
internal static class Paths
{
    public static string Full(string root, string path) =>
        Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Makes BackSync's own folder in the place, unless it is there.</summary>
    public static void CreateOwnFolder(string root) => CreateHidden(PlaceMarker.FolderIn(root));

    public static void CreateHidden(string folder)
    {
        Directory.CreateDirectory(folder);
        try
        {
            File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.Hidden);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Some network drives keep no attributes. The folder does its work when it is visible too.
        }
    }

    /// <summary>The folders above the path, within the place.</summary>
    public static IEnumerable<string> Above(string path)
    {
        for (var end = path.LastIndexOf('/'); end > 0; end = path.LastIndexOf('/', end - 1))
        {
            yield return path[..end];
        }
    }

    /// <summary>The last name in the path.</summary>
    public static string NameOf(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>The path of the folder that holds it; empty for what is in the place itself.</summary>
    public static string FolderOf(string path) => path[..Math.Max(0, path.LastIndexOf('/'))];

    /// <summary>The path of another name in the same folder.</summary>
    public static string Beside(string path, string name) => path[..(path.LastIndexOf('/') + 1)] + name;

    /// <summary>The path for something new: its folders as the side that gets it spells them, its own name as it is (R-CPY-003.C4).</summary>
    /// <param name="side">What the side holds, by <see cref="PathNames.Comparer"/>.</param>
    public static string SpelledIn(IReadOnlyDictionary<string, FileEntry> side, string path)
    {
        var end = path.LastIndexOf('/');
        if (end <= 0)
        {
            return path;
        }

        var above = path[..end];
        return (side.TryGetValue(above, out var known) && known.IsFolder ? known.Path : SpelledIn(side, above)) + path[end..];
    }
}
