using System.Buffers;

namespace BackSync.Core;

/// <summary>What is wrong with a name.</summary>
public enum NameFault
{
    /// <summary>It holds a character that Windows uses for something else.</summary>
    Character,

    /// <summary>It holds a character that cannot be seen.</summary>
    Invisible,

    /// <summary>Windows keeps the name for a device.</summary>
    Reserved,

    /// <summary>It ends with a space or a full stop.</summary>
    Ending,
}

/// <summary>Why Windows does not allow a name.</summary>
/// <param name="Detail">The character or the reserved name that is at fault.</param>
public sealed record NameProblem(NameFault Fault, string Detail);

/// <summary>
/// The names that Windows does not allow (R-CPY-003.C1). The rules are written out here, because .NET only knows those of the system it runs on.
/// </summary>
/// <remarks>https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-file</remarks>
public static class WindowsNames
{
    private static readonly SearchValues<char> Forbidden = SearchValues.Create("<>:\"\\|?*");

    /// <summary>What is wrong with the first name in the path that is not allowed; null when Windows allows them all.</summary>
    public static NameProblem? Find(string path) => path.Split('/').Select(FindIn).FirstOrDefault(p => p is not null);

    /// <summary>The text with a hyphen for each character that a name must not hold, to be used as a part of one.</summary>
    public static string Clean(string text) => string.Concat(text.Select(c => c is '/' or < ' ' || Forbidden.Contains(c) ? '-' : c));

    private static NameProblem? FindIn(string name)
    {
        if (name.AsSpan().IndexOfAny(Forbidden) is >= 0 and var at)
        {
            return new NameProblem(NameFault.Character, name[at..(at + 1)]);
        }

        if (name.FirstOrDefault(c => c < ' ', ' ') is < ' ' and var invisible)
        {
            return new NameProblem(NameFault.Invisible, invisible.ToString());
        }

        // Also with an extension: NUL.txt is the device NUL.
        var stem = name.Split('.', 2)[0];
        if (IsReserved(stem.ToUpperInvariant()))
        {
            return new NameProblem(NameFault.Reserved, stem);
        }

        return name.EndsWith(' ') || name.EndsWith('.') ? new NameProblem(NameFault.Ending, name[^1..]) : null;
    }

    private static bool IsReserved(string stem) =>
        stem is "CON" or "PRN" or "AUX" or "NUL"
        || (stem.Length == 4 && stem[..3] is "COM" or "LPT" && stem[3] is (>= '1' and <= '9') or '\u00B9' or '\u00B2' or '\u00B3');
}
