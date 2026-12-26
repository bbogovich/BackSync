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
}
