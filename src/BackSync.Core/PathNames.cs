using System.Text;

namespace BackSync.Core;

/// <summary>
/// Which paths are one path: those that differ only in upper and lower case, or in how Unicode writes a letter with an
/// accent. A Mac writes it as a letter and a mark, Windows as one character (R-CPY-003.C4).
/// </summary>
public static class PathNames
{
    /// <summary>Compares paths, and sorts a folder before what is in it.</summary>
    public static StringComparer Comparer { get; } = new Spelling();

    /// <summary>The same text for all spellings of one path, for a database.</summary>
    public static string Key(string path) => OneForm(path).ToUpperInvariant();

    /// <summary>The path with each letter written in one way.</summary>
    internal static string OneForm(string path)
    {
        if (Ascii.IsValid(path))
        {
            return path;
        }

        try
        {
            return path.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return path; // half a character, which a file name may hold: it has no other form
        }
    }

    private sealed class Spelling : StringComparer
    {
        public override int Compare(string? x, string? y) =>
            OrdinalIgnoreCase.Compare(x is null ? null : OneForm(x), y is null ? null : OneForm(y));

        public override bool Equals(string? x, string? y) =>
            OrdinalIgnoreCase.Equals(x is null ? null : OneForm(x), y is null ? null : OneForm(y));

        public override int GetHashCode(string obj) => OrdinalIgnoreCase.GetHashCode(OneForm(obj));
    }
}
