namespace BackSync.Core.Tests;

/// <summary>Random changes to folders in memory: files, folders, files that are only online, and names in another case.</summary>
internal static class RandomFolders
{
    /// <param name="day">The new time of a file is up to 1,000 minutes later.</param>
    public static void Change(MemoryPlaces places, Random random, string side, DateTime day)
    {
        string[] names = ["f", "g", "h", "d", "d/f", "d/g", "d/e", "d/e/f", "d/e/g", "x", "x/f"];
        var place = places[side];
        var path = names[random.Next(names.Length)];
        if (random.Next(4) == 0)
        {
            path = path.ToUpperInvariant();
        }

        // As on a real drive, a folder that is there keeps its spelling.
        for (var end = path.IndexOf('/', StringComparison.Ordinal); end > 0; end = path.IndexOf('/', end + 1))
        {
            path = (place.Keys.FirstOrDefault(k => string.Equals(k, path[..end], StringComparison.OrdinalIgnoreCase)) ?? path[..end]) + path[end..];
        }

        var time = day.AddMinutes(random.Next(1000));
        switch (random.Next(8))
        {
            case 0 or 1 or 2 or 3:
                for (var end = path.IndexOf('/', StringComparison.Ordinal); end > 0; end = path.IndexOf('/', end + 1))
                {
                    if (place.TryGetValue(path[..end], out var above) && above is not null)
                    {
                        return; // a file is in the way
                    }

                    place.TryAdd(path[..end], null);
                }

                Delete(place, path);
                place[path] = path.EndsWith("/e", StringComparison.OrdinalIgnoreCase) || (path.Length == 1 && random.Next(5) == 0)
                    ? null
                    : new(new string((char)('a' + random.Next(3)), random.Next(1, 4)), time);
                break;
            case 4 when place.TryGetValue(path, out var file) && file is not null:
                _ = places.OnlineOnly[side].Remove(path) || places.OnlineOnly[side].Add(path);
                break;
            default:
                Delete(place, path);
                break;
        }

        void Delete(SortedDictionary<string, MemoryPlaces.StoredFile?> from, string at)
        {
            foreach (var key in from.Keys.Where(k => IsAt(k, at)).ToList())
            {
                from.Remove(key);
                places.OnlineOnly[side].Remove(key);
            }
        }
    }

    public static bool IsAt(string path, string at) =>
        path.StartsWith(at, StringComparison.OrdinalIgnoreCase) && (path.Length == at.Length || path[at.Length] == '/');
}
