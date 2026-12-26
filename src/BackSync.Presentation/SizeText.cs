using System.Globalization;

namespace BackSync.Presentation;

internal static class SizeText
{
    /// <summary>A size as Windows writes it, rounded up so that what is asked for is enough.</summary>
    public static string Of(long bytes)
    {
        string[] units = ["KB", "MB", "GB", "TB"];
        var size = bytes / 1024.0;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        size = unit == 0 ? Math.Ceiling(size) : Math.Ceiling(size * 10) / 10;
        return $"{size.ToString("0.#", CultureInfo.CurrentCulture)} {units[unit]}";
    }
}
