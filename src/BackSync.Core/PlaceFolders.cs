namespace BackSync.Core;

/// <summary>What a folder looks like from outside.</summary>
/// <param name="CanBeRead">False when it is missing or cannot be opened, or when its marker cannot be read now.</param>
/// <param name="IsEmpty">Whether it holds nothing but, perhaps, BackSync's own folders.</param>
/// <param name="MarkerId">The placeId in its marker; null when there is no marker, or one that makes no sense.</param>
public sealed record FolderLook(bool CanBeRead, bool IsEmpty = true, Guid? MarkerId = null)
{
    /// <summary>Why it cannot be read, as far as Windows says so.</summary>
    public PlaceState Refusal { get; init; } = PlaceState.Away;
}

/// <summary>What the root of a drive says about the drive.</summary>
/// <param name="CanBeRead">False when the drive is away, or when its marker cannot be read now.</param>
/// <param name="DriveId">The driveId in its marker; null when there is no marker, or one that makes no sense.</param>
public sealed record DriveMarkerLook(bool CanBeRead, Guid? DriveId = null);

/// <summary>Looks at folders without changing them.</summary>
public interface IPlaceFolders
{
    FolderLook Look(string folder);

    DriveMarkerLook LookAtDrive(string root);
}

/// <summary>Looks at folders of the file system.</summary>
public sealed class PlaceFolders : IPlaceFolders
{
    /// <inheritdoc/>
    public FolderLook Look(string folder)
    {
        try
        {
            var isEmpty = new DirectoryInfo(folder).EnumerateFileSystemInfos("*", FolderLister.Everything)
                .All(i => Marker.Place.IsFolder(i.Name) || Marker.Drive.IsFolder(i.Name));
            return new FolderLook(true, isEmpty, Marker.Place.ReadIn(folder));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A letter without an address counts as none: "access denied" there can have any reason.
            var isNetwork = folder.StartsWith(NetworkPath.Start, StringComparison.Ordinal);
            return new FolderLook(false) { Refusal = AccessErrors.StateOf(e, isNetwork) };
        }
    }

    /// <inheritdoc/>
    public DriveMarkerLook LookAtDrive(string root)
    {
        try
        {
            return Directory.Exists(root) ? new DriveMarkerLook(true, Marker.Drive.ReadIn(root)) : new DriveMarkerLook(false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new DriveMarkerLook(false);
        }
    }
}
