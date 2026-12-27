using BackSync.Core;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-SETUP-04, R-SYN-002.C4: the question before two folders are matched for the first time.</summary>
public sealed class MatchViewModelTests
{
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private static FileEntry File(string path, int day = 0) => new(path, false, 4, Noon.AddDays(day));

    [Fact]
    public void NothingIsChosenForTheUser()
    {
        List<MatchAnswer> answers = [];
        List<(Side, string)> opened = [];
        var comparison = new MatchComparison([], [File("a.txt")], [], [new(QuestionKind.TwoVersions, "Budget.xlsx", File("Budget.xlsx"), File("Budget.xlsx", 1))], [], []);
        var match = new MatchViewModel(comparison, "this computer", "NAS", 30, a =>
        {
            answers.Add(a);
            return Task.CompletedTask;
        }, (side, path) => opened.Add((side, path)), TimeZoneInfo.Utc);

        Assert.False(match.CanConfirm);
        _ = match.ConfirmAsync();
        Assert.Empty(answers);

        match.Open(match.Differences[0], Side.B);
        Assert.Equal((Side.B, "Budget.xlsx"), Assert.Single(opened));

        match.Choices.Items[3].IsChosen = true;
        _ = match.ConfirmAsync();
        Assert.Equal(new MatchAnswer(MatchChoice.Both, comparison), Assert.Single(answers));
    }

    /// <summary>E3, R-CPY-002.C10: what is replaced is kept for 30 days at least, and the text says so.</summary>
    [Theory]
    [InlineData(0, 30)]
    [InlineData(7, 30)]
    [InlineData(30, 30)]
    [InlineData(90, 90)]
    public void ItSaysForHowLongVersionsAreKept(int keepDays, int days)
    {
        var match = new MatchViewModel(new([], [File("a.txt")], [], [], [], []), "this computer", "NAS", keepDays);

        Assert.Equal($"Nothing is deleted. Versions that are not kept can be brought back for {days} days.", match.Kept);
    }

    [Fact]
    public void WithoutDifferencesThereIsNothingToChoose()
    {
        var match = new MatchViewModel(new([], [File("a.txt")], [], [], [], []), "this computer", "NAS", 30);

        Assert.False(match.HasDifferences);
        Assert.True(match.CanConfirm);
        Assert.Equal(["a.txt"], match.Groups[1].Files);
    }
}
