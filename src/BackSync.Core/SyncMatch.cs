namespace BackSync.Core;

/// <summary>What is done with all files that differ in the first match of a two-way sync (R-SYN-002.C5).</summary>
public enum MatchChoice
{
    /// <summary>The newer version goes to both sides. Without a newer one the file is a question (C6).</summary>
    Newer,
    First,
    Second,

    /// <summary>The first side's version keeps the name, and the second side's gets a new one (C7).</summary>
    Both,

    /// <summary>Each file that differs is a question (C8).</summary>
    OneByOne,
}

/// <summary>What the first match found, before anything is changed (R-SYN-002.C4).</summary>
/// <param name="Same">Files that both sides hold already.</param>
/// <param name="OnlyOnA">Files that side B is going to get.</param>
/// <param name="OnlyOnB">Files that side A is going to get.</param>
/// <param name="Different">What the choice is about, and files on one side that are folders on the other, which stay questions.</param>
/// <param name="Skipped">Paths that are left as they are and are in none of the other lists.</param>
/// <param name="Compared">Files that were read, so that they are not read again after the choice.</param>
public sealed record MatchComparison(
    IReadOnlyList<BaselineEntry> Same, IReadOnlyList<FileEntry> OnlyOnA, IReadOnlyList<FileEntry> OnlyOnB,
    IReadOnlyList<SyncQuestion> Different, IReadOnlyList<SkippedPath> Skipped, IReadOnlyList<ComparedFile> Compared);

/// <summary>The user's choice, and what it was made about. A file that differs otherwise by now becomes a question.</summary>
public sealed record MatchAnswer(MatchChoice Choice, MatchComparison Shown);

/// <summary>Where a link stands with its first match (M-LNK-1.F5).</summary>
/// <param name="IsDone">Whether it was completed.</param>
/// <param name="NameOfB">The name of the place on side B, for <see cref="MatchChoice.Both"/>.</param>
/// <param name="Answer">What the user has chosen, if anything yet.</param>
/// <param name="SetDone">Remembers that it is completed, or that it has to be done again (R-SYN-002.C9).</param>
public sealed record SyncMatch(bool IsDone, string NameOfB, MatchAnswer? Answer, Action<bool> SetDone);

/// <summary>What a plan of the first match goes by. Nothing is known of an earlier state, so nothing is removed (R-SYN-002.C1).</summary>
/// <param name="Compared">The files that were read.</param>
/// <param name="NameOfB">The name of the place on side B.</param>
/// <param name="Answer">What the user has chosen; without it every file that differs is a question.</param>
internal sealed class MatchRules(IReadOnlyList<ComparedFile> compared, string nameOfB, MatchAnswer? answer)
{
    private readonly Dictionary<string, string?> _hashes = compared.ToDictionary(c => c.Original.Path, c => c.Hash);

    private readonly Dictionary<string, SyncQuestion> _shown =
        (answer?.Shown.Different ?? []).ToDictionary(q => q.Path, PathNames.Comparer);

    /// <summary>What both sides hold when the two files are taken for equal, or null (C2, C3).</summary>
    public BaselineEntry? AgreedOn(FileEntry a, FileEntry b)
    {
        var hash = _hashes.GetValueOrDefault(a.Path);
        return a.Size == b.Size && (hash is not null || !BackupPlanner.TimeDiffers(a, b))
            ? new BaselineEntry(a.Path, false, a.Size, a.ModifiedUtc, b.Size, b.ModifiedUtc, hash)
            : null;
    }

    /// <summary>What is done with two files that differ. The answer counts for the versions that were shown, and no others.</summary>
    public MatchChoice ChoiceFor(FileEntry a, FileEntry b) =>
        _shown.GetValueOrDefault(a.Path) is { A: { } shownA, B: { } shownB } && shownA.IsSameFile(a) && shownB.IsSameFile(b)
            ? answer!.Choice switch
            {
                MatchChoice.Newer when !BackupPlanner.TimeDiffers(a, b) => MatchChoice.OneByOne,
                MatchChoice.Newer => a.ModifiedUtc > b.ModifiedUtc ? MatchChoice.First : MatchChoice.Second,
                var choice => choice,
            }
            : MatchChoice.OneByOne;

    public string NameOfB => nameOfB;

    /// <summary>The first name for side B's version that is free (C7), like "Budget (from NAS) 2.xlsx".</summary>
    public static string NewNameFor(string name, string nameOfB, Func<string, bool> isFree)
    {
        var dot = name.LastIndexOf('.') is > 0 and var last ? last : name.Length;
        var stem = $"{name[..dot]} (from {WindowsNames.Clean(nameOfB)})";
        return Enumerable.Range(1, int.MaxValue).Select(n => (n == 1 ? stem : $"{stem} {n}") + name[dot..]).First(isFree);
    }
}
