using System.Globalization;

namespace BackSync.Presentation;

internal static class SizeText
{
    /// <summary>
    /// A size as Windows writes it, rounded up so that what is asked for is enough; what is available is rounded down.
    /// </summary>
    public static string Of(long bytes, bool isAvailable = false)
    {
        string[] units = ["KB", "MB", "GB", "TB"];
        var size = bytes / 1024.0;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        var steps = unit == 0 ? 1 : 10;
        size = (isAvailable ? Math.Floor(size * steps) : Math.Ceiling(size * steps)) / steps;
        return $"{size.ToString("0.#", CultureInfo.CurrentCulture)} {units[unit]}";
    }
}
