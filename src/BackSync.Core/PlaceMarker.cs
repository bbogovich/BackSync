using System.Text.Json;

namespace BackSync.Core;

/// <summary>The file that gives a folder its identity (M-PLC-1): <c>.backsync/place.json</c>.</summary>
internal static class PlaceMarker
{
    public const string FolderName = ".backsync";

    private const string PlaceId = "placeId";

    public static string FolderIn(string root) => Path.Combine(root, FolderName);

    public static string PathIn(string root) => Path.Combine(root, FolderName, "place.json");

    public static bool IsFolder(string name) => name.Equals(FolderName, StringComparison.OrdinalIgnoreCase);

    public static string Write(Guid placeId) =>
        JsonSerializer.Serialize(new Dictionary<string, Guid> { [PlaceId] = placeId });

    /// <summary>The placeId, or null when the text holds none.</summary>
    public static Guid? Read(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(PlaceId, out var id)
                && id.ValueKind == JsonValueKind.String
                && id.TryGetGuid(out var placeId)
                    ? placeId
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
