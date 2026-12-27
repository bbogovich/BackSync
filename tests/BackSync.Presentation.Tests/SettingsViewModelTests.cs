using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-SET-01.E2 to E4, I1: each change applies at once, and is taken back when it cannot be saved.</summary>
public sealed class SettingsViewModelTests : IDisposable
{
    private readonly MemoryStore _store = new();
    private readonly Scheduler _scheduler;

    public SettingsViewModelTests()
    {
        var (time, files) = (new FakeTime(TaskCardTests.Now), new MemoryPlaces());
        var drives = new DriveRegistry(_store, new FakePartitions(), files, files, time);
        _scheduler = new Scheduler(
            _store, new PlaceRegistry(_store, files, files, new FakeLetters(), drives, time),
            new DriveWork(drives, new FakeRemoval([]), time), new FakePower(), time);
    }

    public void Dispose()
    {
        _scheduler.Dispose();
        _store.Dispose();
    }

    [Fact]
    public async Task ItIsOnToBeginWithAndAChangeAppliesAtOnce()
    {
        var model = new SettingsViewModel(_scheduler);
        Assert.True(model.IsEasyOnBattery);

        model.IsEasyOnBattery = false;
        await model.Saving;

        Assert.Equal((false, null), (model.IsEasyOnBattery, model.Problem));
        Assert.False(_store.GetSettings().IsEasyOnBattery);
        Assert.False(new SettingsViewModel(_scheduler).IsEasyOnBattery);
    }

    [Fact]
    public async Task AChangeThatCannotBeSavedIsTakenBack()
    {
        var model = new SettingsViewModel(_scheduler);
        _store.BeforeWrite = () => throw new IOException("made up");

        model.IsEasyOnBattery = false;
        await model.Saving;
        Assert.Equal((true, Texts.NotSavedProblem.Text), (model.IsEasyOnBattery, model.Problem));

        model.LeavesOutTemporary = false;
        model.KeepDays.Choose(7);
        model.NewName = "*.iso";
        model.AddCommand.Execute(null);
        await model.Saving;

        Assert.Equal((true, 30, Texts.NotSavedProblem.Text), (model.LeavesOutTemporary, model.KeepDays.Chosen!.Value, model.Problem));
        Assert.Empty(model.Names);
    }

    /// <summary>E2: 30 days to begin with, and only what new tasks are suggested.</summary>
    [Fact]
    public async Task TheDaysForNewTasksAreRemembered()
    {
        var model = new SettingsViewModel(_scheduler);
        Assert.Equal((30, null), (model.KeepDays.Chosen!.Value, model.KeepWarning));

        model.KeepDays.Choose(0);
        await model.Saving;
        Assert.Equal((0, Texts.SetupKeepWarning), (_store.GetSettings().KeepDays, model.KeepWarning));

        // From another computer, or set by hand: it stays possible.
        _store.ChangeSettings(s => s with { KeepDays = 45 });
        Assert.Equal(45, new SettingsViewModel(_scheduler).KeepDays.Chosen!.Value);
    }

    /// <summary>E3: the switch is on to begin with; changes made quickly after each other are all kept.</summary>
    [Fact]
    public async Task NamesAreAddedAndTakenOffAgain()
    {
        var model = new SettingsViewModel(_scheduler);
        Assert.True(model.LeavesOutTemporary);
        Assert.False(model.HasNames);

        model.LeavesOutTemporary = false;
        model.NewName = " *.iso ";
        model.AddCommand.Execute(null);
        Assert.Equal("", model.NewName);
        model.NewName = "Games";
        model.AddCommand.Execute(null);
        await model.Saving;

        Assert.Equal(new LeaveOutRules(false, ["*.iso", "Games"]), _store.GetSettings().LeaveOut);
        Assert.Equal(["*.iso", "Games"], model.Names.Select(n => n.Text));
        Assert.True(model.HasNames);

        model.Names[0].RemoveCommand.Execute(null);
        await model.Saving;
        Assert.Equal(["Games"], _store.GetSettings().LeaveOut.Names);
        Assert.Contains("*.iso", model.Note, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("*", "“*”")]
    [InlineData("*.*", "“*.*”")]
    [InlineData(@"C:\Games", @"“C:\Games”")]
    [InlineData("a|b", "“a|b”")]
    [InlineData("GAMES", "“GAMES”")]
    public async Task ANameThatCannotBeUsedIsNotAddedAndTheUserIsTold(string name, string told)
    {
        _store.ChangeSettings(s => s with { LeaveOut = s.LeaveOut.With("Games") });
        var model = new SettingsViewModel(_scheduler) { NewName = name };

        model.AddCommand.Execute(null);
        await model.Saving;

        Assert.Contains(told, model.NameProblem!, StringComparison.Ordinal);
        Assert.Equal(name, model.NewName);
        Assert.Equal(["Games"], _store.GetSettings().LeaveOut.Names);

        model.NewName += "x";
        Assert.Null(model.NameProblem);
    }

    /// <summary>What a name means is said before it is added, for someone who has never seen a "*".</summary>
    [Fact]
    public void WhatANameMeansIsSaidInWords()
    {
        var model = new SettingsViewModel(_scheduler);
        Assert.Null(model.NewMeaning);

        Assert.Equal("Every file and folder whose name ends with “.iso”", Meaning("*.iso"));
        Assert.Equal("Every file and folder whose name begins with “Draft”", Meaning("Draft*"));
        Assert.Equal("Every file and folder that has “old” in its name", Meaning("*old*"));
        Assert.Equal("Every file and folder that is called “Games”, whatever its folder", Meaning("Games"));
        Assert.Equal("Every file and folder whose name is like “IMG?.*”; * stands for any characters, ? for one", Meaning("IMG?.*"));
        Assert.Null(Meaning("*"));

        string? Meaning(string name)
        {
            model.NewName = name;
            return model.NewMeaning;
        }
    }

    /// <summary>E5, E6: after a copy was loaded, the page shows what came with it.</summary>
    [Fact]
    public void WhatWasLoadedIsShown()
    {
        var opened = 0;
        var model = new SettingsViewModel(
            _scheduler, () => _store.ChangeSettings(s => s with { LeaveOut = s.LeaveOut.With("*.iso"), KeepDays = 90 }), () => opened++);

        model.LoadCommand.Execute(null);
        model.AboutCommand.Execute(null);

        Assert.Equal((90, 1), (model.KeepDays.Chosen!.Value, opened));
        Assert.Equal("*.iso", Assert.Single(model.Names).Text);
        Assert.False(new SettingsViewModel(_scheduler).LoadCommand.CanExecute(null));
    }
}
