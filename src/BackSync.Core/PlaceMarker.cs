using System.Text.Json;

namespace BackSync.Core;

/// <summary>A small hidden file that says who its folder or drive is: one identity under one name.</summary>
internal sealed class Marker(string folderName, string fileName, string key)
{
    /// <summary>In each place (M-PLC-1): <c>.backsync/place.json</c>.</summary>
    public static readonly Marker Place = new(PlaceMarker.FolderName, "place.json", "placeId");

    /// <summary>At the root of each drive (M-DRV-1): <c>.backsync-drive/drive.json</c>.</summary>
    public static readonly Marker Drive = new(".backsync-drive", "drive.json", "driveId");

    public string FolderName => folderName;

    public string FileName => fileName;

    public string FolderIn(string root) => Path.Combine(root, folderName);

    public string PathIn(string root) => Path.Combine(root, folderName, fileName);

    public bool IsFolder(string name) => name.Equals(folderName, StringComparison.OrdinalIgnoreCase);

    public string Write(Guid id) => JsonSerializer.Serialize(new Dictionary<string, Guid> { [key] = id });

    /// <summary>The identity, or null when the text holds none.</summary>
    public Guid? Read(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(key, out var value)
                && value.ValueKind == JsonValueKind.String
                && value.TryGetGuid(out var id)
                    ? id
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The identity in the marker below the root, or null when there is none, or one that makes no sense. Any other
    /// error is not caught: a marker that cannot be read now is not a missing one.
    /// </summary>
    public Guid? ReadIn(string root)
    {
        try
        {
            return Read(File.ReadAllText(PathIn(root)));
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }
}

/// <summary>BackSync's own folder in a place.</summary>
internal static class PlaceMarker
{
    public const string FolderName = ".backsync";

    public static string FolderIn(string root) => Marker.Place.FolderIn(root);

    public static bool IsFolder(string name) => Marker.Place.IsFolder(name);
}
