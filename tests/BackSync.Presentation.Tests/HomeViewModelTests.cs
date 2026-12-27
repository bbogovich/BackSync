using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-HOME-01: a card for every task, and one place for what needs the user.</summary>
public class HomeViewModelTests
{
    private static readonly RunResult Clean = TaskCardTests.Clean;
    private readonly FakeTime _time = new(TaskCardTests.Now);
    private readonly TaskCardTests.BackupFacts _facts;

    public HomeViewModelTests() => _facts = new(_time, "/nas");

    private TaskCard Card(
        TaskPurpose purpose, TaskCardTests.OneRun? run = null, string name = "Photos", int keepDays = 30, TaskCardTests.BackupFacts? facts = null,
        LargeChangeAnswers? large = null, Action<Guid, MatchAnswer>? match = null)
    {
        facts ??= _facts;
        return TaskCardTests.WithoutContext(() => new TaskCard(
            facts.Record(run ?? ((_, _) => Clean)), look => [facts.Read(look)], "/laptop", "/nas", _time, large: large, match: match,
            setup: new CardSetup(name, purpose, keepDays)));
    }

    private HomeViewModel Home(params TaskCard[] cards) =>
        TaskCardTests.WithoutContext(() => new HomeViewModel(cards, _time, addTask: _ => { }));

    /// <summary>S1: with no task the purposes are offered, already chosen in the setup that they open.</summary>
    [Fact]
    public void WithoutATaskThePurposesAreOffered()
    {
        List<TaskPurpose?> opened = [];
        using var home = TaskCardTests.WithoutContext(() => new HomeViewModel([], _time, addTask: opened.Add));

        Assert.Equal((true, Texts.EmptyTitle, null), (home.IsEmpty, home.Title, home.Notice));
        Assert.False(home.UpdateCommand.CanExecute(null));
        home.AddSameCommand.Execute(null);
        home.AddBackupCommand.Execute(null);
        home.AddCheckpointCommand.Execute(null);
        home.AddTaskCommand.Execute(null);
        Assert.Equal([TaskPurpose.Same, TaskPurpose.Backup, TaskPurpose.Checkpoint, null], opened);
    }

    /// <summary>When its data cannot be read, BackSync does not say that nothing was set up.</summary>
    [Fact]
    public void ABrokenStoreIsNotAnEmptyHome()
    {
        using var home = TaskCardTests.WithoutContext(() => new HomeViewModel([], _time, "Broken."));

        Assert.Equal((false, LinkStatus.Problem, "Broken."), (home.IsEmpty, home.Overall, home.Notice));
        Assert.False(home.AddTaskCommand.CanExecute(null));
    }

    /// <summary>All tasks run one after the other, and what is kept the same comes before the backups of it.</summary>
    [Fact]
    public async Task UpdatingAllBeginsWithTheFoldersKeptTheSame()
    {
        List<string> ran = [];
        TaskCard Named(string name, TaskPurpose purpose) => Card(
            purpose, (_, _) =>
            {
                ran.Add(name);
                return Clean;
            }, name, facts: new(_time));
        using var home = Home(Named("a", TaskPurpose.Backup), Named("b", TaskPurpose.Same));

        await home.UpdateAllAsync();

        Assert.Equal(["b", "a"], ran);
        Assert.Equal((LinkStatus.UpToDate, Texts.HomeTitleAllWell), (home.Overall, home.Title));
    }

    /// <summary>The icon shows the most serious task, and a task that was just set up counts at once.</summary>
    [Fact]
    public async Task TheMostSeriousTaskDecides()
    {
        var well = Card(TaskPurpose.Backup, facts: new(_time));
        using var home = Home(well);
        await home.UpdateAllAsync();
        Assert.Equal(LinkStatus.UpToDate, home.Overall);

        home.Add(Card(TaskPurpose.Same, name: "New"));

        Assert.Equal((2, LinkStatus.NoBackupYet), (home.Cards.Count, home.Overall));
        Assert.Equal(LinkStatus.UpToDate, well.Status);
    }

    /// <summary>R-BAK-001.C7: two filled folders wait for the user, and the answer starts the run that carries it out.</summary>
    [Fact]
    public async Task HowTwoFoldersMatchIsAskedFromHome()
    {
        FileEntry file = new("a", false, 1, TaskCardTests.Now.UtcDateTime);
        MatchComparison comparison = new([], [], [], [new(QuestionKind.TwoVersions, "a", file, file with { Size = 2 })], [], []);
        MatchAnswer? answer = null;
        using var home = Home(Card(
            TaskPurpose.Same, (_, _) => answer is null ? Clean with { Outcome = RunOutcome.Held, Comparison = comparison } : Clean,
            match: (link, given) => answer = link == _facts.Id ? given : null));
        MatchViewModel? opened = null;
        home.MatchOpened += (_, e) => opened = e;

        await home.UpdateAllAsync();
        Assert.Equal(LinkStatus.NeedsYou, home.Overall);
        Assert.True(home.OpenQuestion(_facts.Id));
        Assert.Equal(("“/laptop”", "“/nas”", false), (opened!.FirstName, opened.SecondName, opened.CanConfirm));

        opened.Choices.Choose(MatchChoice.Both);
        await opened.ConfirmAsync();

        Assert.Equal(new MatchAnswer(MatchChoice.Both, comparison), answer);
        Assert.Equal(LinkStatus.UpToDate, home.Overall);
    }

    /// <summary>R-SAF-003.C8: in a task that works both ways the question names the folder where the files went.</summary>
    [Theory]
    [InlineData(Side.A, "/laptop", "/nas")]
    [InlineData(Side.B, "/nas", "/laptop")]
    public async Task ALargeChangeNamesTheSideWhereItArose(Side side, string arose, string other)
    {
        var change = Large.Change(gone: 340, known: 500) with { Arose = side };
        LargeChange? agreed = null;
        using var home = Home(Card(
            TaskPurpose.Same, (_, _) => agreed is null ? Clean with { Outcome = RunOutcome.Held, Large = [change] } : Clean,
            large: new((_, c) => agreed = c, (_, _, _) => Clean)));
        LargeChangeViewModel? asked = null;
        home.QuestionOpened += (_, e) => asked = e;

        await home.UpdateAllAsync();
        home.OpenQuestionCommand.Execute(null);

        Assert.Contains($"“{arose}”", asked!.What, StringComparison.Ordinal);
        Assert.Contains($"“{other}” still has them", asked.Explanation, StringComparison.Ordinal);
        Assert.DoesNotContain("backup", asked.What + asked.Explanation + asked.ProceedText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>What is not kept is never promised to be.</summary>
    [Theory]
    [InlineData(TaskPurpose.Same)]
    [InlineData(TaskPurpose.Backup)]
    public void ATaskThatKeepsNothingSaysSo(TaskPurpose purpose)
    {
        using var kept = Card(purpose);
        using var not = Card(purpose, keepDays: 0);

        Assert.Contains("30 days", kept.Rules, StringComparison.Ordinal);
        Assert.DoesNotContain("days", not.Rules, StringComparison.Ordinal);
        Assert.Contains("not", not.Rules, StringComparison.Ordinal);
    }
}
