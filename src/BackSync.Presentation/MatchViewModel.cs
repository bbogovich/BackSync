using System.ComponentModel;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>One line of the comparison: how many files, and which (DLG-SETUP-04.E1).</summary>
public sealed record MatchGroup(string Text, IReadOnlyList<string> Files);

/// <summary>A file that is not the same in both folders, with the date of each version (DLG-SETUP-04.E4).</summary>
public sealed record MatchDifference(string Path, string First, string Second);

/// <summary>Asks how two folders that both contain files are matched for the first time (DLG-SETUP-04, R-SYN-002).</summary>
/// <remarks>Closing it decides nothing.</remarks>
public sealed class MatchViewModel : INotifyPropertyChanged
{
    private readonly Func<MatchAnswer, Task> _confirm;
    private readonly Action<Side, string>? _open;

    /// <param name="nameA">What to call the place of the first folder, inside a sentence.</param>
    /// <param name="keepDays">For how many days the task keeps files. What the match replaces stays 30 at least (R-CPY-002.C10).</param>
    /// <param name="confirm">Carries out the answer.</param>
    /// <param name="open">Opens a version of a file.</param>
    public MatchViewModel(
        MatchComparison comparison, string nameA, string nameB, int keepDays, Func<MatchAnswer, Task>? confirm = null,
        Action<Side, string>? open = null, TimeZoneInfo? zone = null)
    {
        (Comparison, FirstName, SecondName, _open) = (comparison, nameA, nameB, open);
        _confirm = confirm ?? (_ => Task.CompletedTask);
        zone ??= TimeZoneInfo.Local;
        Groups =
        [
            Group(Texts.MatchSame, [.. comparison.Same.Where(s => !s.IsFolder).Select(s => s.Path)]),
            Group(Texts.MatchOnlyOn, PathsOf(comparison.OnlyOnA), nameA, nameB),
            Group(Texts.MatchOnlyOn, PathsOf(comparison.OnlyOnB), nameB, nameA),
            Group(Texts.MatchDifferent, [.. comparison.Different.Select(d => d.Path)]),
        ];
        if (comparison.Skipped.Count > 0)
        {
            Groups = [.. Groups, Group(Texts.MatchSkipped, [.. comparison.Skipped.Select(s => s.Path)])];
        }

        Differences = [.. comparison.Different.Select(d => new MatchDifference(d.Path, DateOf(d.A), DateOf(d.B)))];
        Kept = Texts.Format(Texts.MatchKept, SetAsideRule.AtLeastThirty(keepDays));
        Choices = new(
            () => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)), // every property
            (MatchChoice.Newer, Texts.MatchNewer, Texts.MatchHint),
            (MatchChoice.First, Texts.Format(Texts.MatchKeepOn, nameA), null),
            (MatchChoice.Second, Texts.Format(Texts.MatchKeepOn, nameB), null),
            (MatchChoice.Both, Texts.MatchBoth, null),
            (MatchChoice.OneByOne, Texts.MatchOneByOne, null));

        string DateOf(FileEntry? file) => file is null ? Texts.FileDeleted
            : TimeZoneInfo.ConvertTimeFromUtc(file.ModifiedUtc, zone).ToString("g", System.Globalization.CultureInfo.CurrentCulture);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MatchComparison Comparison { get; }

    public string FirstName { get; }

    public string SecondName { get; }

    public IReadOnlyList<MatchGroup> Groups { get; }

    public IReadOnlyList<MatchDifference> Differences { get; }

    /// <summary>Without any there is nothing to choose, but the user still sees what will be copied (S2).</summary>
    public bool HasDifferences => Differences.Count > 0;

    /// <summary>What can be done with the files that differ. None is chosen for the user.</summary>
    public Choices<MatchChoice> Choices { get; }

    public string Kept { get; }

    /// <summary>What the user has chosen, or null while that is missing.</summary>
    public MatchAnswer? Answer => !HasDifferences ? new MatchAnswer(MatchChoice.Newer, Comparison)
        : Choices.Chosen is { } chosen ? new MatchAnswer(chosen.Value, Comparison) : null;

    public bool CanConfirm => Answer is not null;

    public Task ConfirmAsync() => Answer is { } answer ? _confirm(answer) : Task.CompletedTask;

    /// <summary>Opens one version, so that the user can look before choosing.</summary>
    public void Open(MatchDifference difference, Side side) => _open?.Invoke(side, difference.Path);

    private static IReadOnlyList<string> PathsOf(IReadOnlyList<FileEntry> files) => [.. files.Where(f => !f.IsFolder).Select(f => f.Path)];

    private static MatchGroup Group(string text, IReadOnlyList<string> files, params string[] names) =>
        new(Texts.Format(text, [LargeChangeViewModel.FilesOf(files.Count), .. names]), files);
}
