using System.IO.Enumeration;

namespace BackSync.Core;

/// <summary>Why a name cannot be put on the list of names to leave out.</summary>
public enum LeaveOutProblem
{
    /// <summary>Nothing was typed.</summary>
    Empty,

    /// <summary>It has the separator of folders in it. Names are compared one by one, never a whole path.</summary>
    HasFolder,

    /// <summary>No file can have such a name.</summary>
    NotAllowed,

    /// <summary>It would leave out everything, or nearly everything.</summary>
    TooMuch,

    /// <summary>It is on the list already.</summary>
    Known,

    /// <summary>The list is full.</summary>
    TooMany,
}

/// <summary>
/// Which files and folders are left out because of their names (R-SCN-001.C3). A name counts for files and folders at
/// every level, in upper and lower case alike; <c>*</c> stands for any characters, <c>?</c> for one. A folder that is
/// left out is left out with all that is in it.
/// </summary>
/// <param name="Temporary">Leave out what programs, Windows and Mac make for themselves.</param>
/// <param name="Names">The user's own names.</param>
public sealed record LeaveOutRules(bool Temporary, IReadOnlyList<string> Names)
{
    /// <summary>The most names the user can have.</summary>
    public const int MostNames = 200;

    private const int LongestName = 255;

    // BackSync's own folders and files, and those of Windows that nobody can copy. The marker is among them: a copied
    // one would make two folders look like one place.
    private static readonly string[] Always =
    [
        PlaceMarker.FolderName, Marker.Drive.FolderName, "BackSync Checkpoints", "*" + FileMover.PartSuffix,
        "$RECYCLE.BIN", "System Volume Information",
    ];

    private static readonly string[] MadeByPrograms = ["~$*", "*.tmp", "Thumbs.db", "desktop.ini", ".DS_Store", "._*"];

    /// <summary>What holds before the user changes anything.</summary>
    public static LeaveOutRules Standard { get; } = new(true, []);

    /// <summary>Whether the path is left out whatever the user chooses.</summary>
    internal static bool IsAlways(string path) => path.Split('/').Any(name => Matches(Always, name));

    /// <summary>Whether a scan leaves the path out, for its own name or that of a folder above it.</summary>
    public bool LeavesOut(string path) => path.Split('/').Any(LeavesOutName);

    /// <summary>Whether a file or folder with this name is left out.</summary>
    public bool LeavesOutName(string name) =>
        Matches(Always, name) || (Temporary && Matches(MadeByPrograms, name)) || Matches(Names, name);

    /// <summary>What stands in the way of adding the name, or null. Spaces around it do not count.</summary>
    public LeaveOutProblem? Check(string name) =>
        ProblemOf(name.Trim()) ?? (Names.Contains(name.Trim(), PathNames.Comparer) ? LeaveOutProblem.Known
            : Names.Count >= MostNames ? LeaveOutProblem.TooMany
            : null);

    /// <summary>With one name more; it has been checked.</summary>
    public LeaveOutRules With(string name) => Check(name) is null
        ? this with { Names = [.. Names, name.Trim()] } : throw new ArgumentException("It cannot be left out.", nameof(name));

    public LeaveOutRules Without(string name) => this with { Names = [.. Names.Where(n => !PathNames.Comparer.Equals(n, name))] };

    public bool Equals(LeaveOutRules? other) => other is not null && Temporary == other.Temporary && Names.SequenceEqual(other.Names);

    public override int GetHashCode() => HashCode.Combine(Temporary, Names.Count);

    /// <summary>What is wrong with the name itself. Rules that come from elsewhere are checked with it too.</summary>
    internal static LeaveOutProblem? ProblemOf(string name)
    {
        if (name.Length == 0)
        {
            return LeaveOutProblem.Empty;
        }

        if (name.AsSpan().IndexOfAny('/', '\\') >= 0)
        {
            return LeaveOutProblem.HasFolder;
        }

        if (name.Length > LongestName || name is "." or ".." || name.Any(c => char.IsControl(c) || c is ':' or '"' or '<' or '>' or '|'))
        {
            return LeaveOutProblem.NotAllowed;
        }

        // "*", "*.*" and "???" are every name, and "*e*" nearly every one. "*.c" is one kind of file.
        var told = name.Where(c => c is not ('*' or '?')).ToList();
        return told.Count < name.Length && (told.Count < 2 || told.TrueForAll(c => c is '.' or ' ')) ? LeaveOutProblem.TooMuch : null;
    }

    private static bool Matches(IReadOnlyList<string> patterns, string name)
    {
        var one = PathNames.OneForm(name);
        return patterns.Any(p => FileSystemName.MatchesSimpleExpression(PathNames.OneForm(p), one));
    }
}
