namespace BackSync.Core;

/// <summary>Paths of a place, and its hidden folder.</summary>
internal static class Paths
{
    public static string Full(string root, string path) =>
        Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Makes BackSync's own folder in the place, unless it is there.</summary>
    public static void CreateOwnFolder(string root)
    {
        var folder = PlaceMarker.FolderIn(root);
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
}
