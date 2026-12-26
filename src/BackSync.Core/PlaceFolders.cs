namespace BackSync.Core;

/// <summary>What a folder looks like from outside.</summary>
/// <param name="CanBeRead">False when it is missing or cannot be opened, or when its marker cannot be read now.</param>
/// <param name="IsEmpty">Whether it holds nothing but, perhaps, BackSync's own folder.</param>
/// <param name="MarkerId">The placeId in its marker; null when there is no marker, or one that makes no sense.</param>
public sealed record FolderLook(bool CanBeRead, bool IsEmpty = true, Guid? MarkerId = null);

/// <summary>Looks at folders without changing them.</summary>
public interface IPlaceFolders
{
    FolderLook Look(string folder);
}

/// <summary>Looks at folders of the file system.</summary>
public sealed class PlaceFolders : IPlaceFolders
{
    /// <inheritdoc/>
    public FolderLook Look(string folder)
    {
        try
        {
            var isEmpty = new DirectoryInfo(folder).EnumerateFileSystemInfos("*", FolderScanner.Everything)
                .All(i => PlaceMarker.IsFolder(i.Name));
            return new FolderLook(true, isEmpty, ReadMarker(folder));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new FolderLook(false);
        }
    }

    // Any other error is not caught here: a marker that cannot be read now is not a missing one.
    private static Guid? ReadMarker(string folder)
    {
        try
        {
            return PlaceMarker.Read(File.ReadAllText(PlaceMarker.PathIn(folder)));
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }
}
