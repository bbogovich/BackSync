using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-SET-01.E1 and the attention bar of Home: what is said about starting with Windows is what Windows does (R-RUN-001).</summary>
public sealed class StartWithWindowsViewTests : IDisposable
{
    private const string Program = "/programs/BackSync/BackSync.exe";

    private readonly MemoryStore _store = new();
    private readonly Scheduler _scheduler;
    private readonly FakeStartEntry _entry = new();
    private readonly HashSet<string> _there = [Program, "/other/BackSync.exe"];

    public StartWithWindowsViewTests()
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
    public void TheUserSwitchesItOnAndOff()
    {
        var model = Settings();
        Assert.Equal((true, false, true, Texts.StartOff, null), (model.HasStart, model.StartsWithWindows, model.CanChangeStart, model.StartAbout, model.OpenStartText));

        model.StartsWithWindows = true;
        Assert.Equal((true, Texts.StartOn), (model.StartsWithWindows, model.StartAbout));
        Assert.Equal(StartWithWindows.CommandFor(Program), _entry.Command);

        model.StartsWithWindows = false;
        Assert.Equal((false, null), (model.StartsWithWindows, _entry.Command));
    }

    /// <summary>The user's own switch in Windows is shown, and only the way to it is offered.</summary>
    [Fact]
    public void WhatIsOffInWindowsIsSwitchedOnOnlyThere()
    {
        _entry.Command = StartWithWindows.CommandFor(Program);
        _entry.Switch = [3];
        var opened = 0;
        var model = Settings(open: () => opened++);
        Assert.Equal(
            (false, false, Texts.StartOffInWindows, Texts.StartOpenWindows),
            (model.StartsWithWindows, model.CanChangeStart, model.StartAbout, model.OpenStartText));

        model.StartsWithWindows = true;
        Assert.Equal((false, 0), (model.StartsWithWindows, _entry.Writes));
        model.OpenStartCommand.Execute(null);
        Assert.Equal(1, opened);

        _entry.Switch = [2]; // switched on there meanwhile
        model.LookAtStart();
        Assert.Equal((true, true), (model.StartsWithWindows, model.CanChangeStart));
    }

    [Fact]
    public void AnEntryForAnotherProgramIsSaidAndCanBePutRight()
    {
        _entry.Command = StartWithWindows.CommandFor("/other/BackSync.exe");
        var model = Settings();
        Assert.Equal((false, ProgramViewModelTests.Filled(Texts.StartElsewhere, "/other/BackSync.exe")), (model.StartsWithWindows, model.StartAbout));

        _entry.Command = StartWithWindows.CommandFor("/gone/BackSync.exe");
        model.LookAtStart();
        Assert.Equal((false, true, ProgramViewModelTests.Filled(Texts.StartLost, "/gone/BackSync.exe")), (model.StartsWithWindows, model.CanChangeStart, model.StartAbout));

        model.StartsWithWindows = true;
        Assert.Equal((true, Texts.StartOn), (model.StartsWithWindows, model.StartAbout));
    }

    /// <summary>A copy in another folder, or one that a developer has built, shows it and changes nothing.</summary>
    [Fact]
    public void OnlyTheInstalledOneCanChangeIt()
    {
        var model = Settings(running: "/build/BackSync.exe");
        Assert.Equal((false, false, Texts.StartNotInstalled), (model.StartsWithWindows, model.CanChangeStart, model.StartAbout));

        _entry.Command = StartWithWindows.CommandFor(Program);
        model.LookAtStart();
        Assert.Equal((true, false, Texts.StartOn + " " + Texts.StartOnlyInstalled), (model.StartsWithWindows, model.CanChangeStart, model.StartAbout));

        model.StartsWithWindows = false;
        Assert.Equal((true, 0), (model.StartsWithWindows, _entry.Writes));
    }

    [Fact]
    public void AChangeThatWindowsRefusesIsTakenBackAndSaid()
    {
        var model = Settings();
        _entry.Fails = new UnauthorizedAccessException();

        model.StartsWithWindows = true;

        Assert.Equal((false, Texts.NotSavedProblem.Text), (model.StartsWithWindows, model.Problem));
        Assert.False(new SettingsViewModel(_scheduler).HasStart);
    }

    /// <summary>An entry that leads nowhere is noticed: nothing else would say that no backup runs after the next sign-in.</summary>
    [Fact]
    public void HomeSaysWhenWindowsLooksForAProgramThatIsGone()
    {
        _entry.Command = StartWithWindows.CommandFor("/gone/BackSync.exe");
        using var home = Home(Program);
        Assert.Equal(Texts.NoticeStartLost.With("/gone/BackSync.exe"), home.Notice);
        using var moved = Home("/moved/BackSync.exe");
        Assert.Equal(Texts.NoticeProgramMoved.With("/gone/BackSync.exe"), moved.Notice);

        _entry.Command = StartWithWindows.CommandFor(Program);
        home.LookAtStart();
        Assert.Null(home.Notice);
    }

    /// <summary>Switched off is the user's wish, which needs no notice.</summary>
    [Fact]
    public void HomeIsSilentWhenItIsOff()
    {
        using var home = Home(Program);
        Assert.Null(home.Notice);
        _entry.Command = StartWithWindows.CommandFor(Program);
        _entry.Switch = [3];
        home.LookAtStart();
        Assert.Null(home.Notice);
    }

    /// <summary>The page is looked at again with Home, because the user comes back from the settings of Windows.</summary>
    [Fact]
    public void ThePageThatIsOpenIsLookedAtAgain()
    {
        using var home = TaskCardTests.WithoutContext(() => new HomeViewModel([], addTask: _ => { }, scheduler: _scheduler, start: Start(Program)));
        home.SettingsCommand.Execute(null);
        var page = Assert.IsType<SettingsViewModel>(home.Page);

        _entry.Command = StartWithWindows.CommandFor(Program);
        home.LookAtStart();

        Assert.True(page.StartsWithWindows);
        Assert.Same(page, home.Page);
    }

    /// <summary>R-RUN-001.C1: when Windows starts it no window opens, unless BackSync cannot work.</summary>
    [Fact]
    public void TheWindowOpensAtSignInOnlyWhenBackSyncCannotWork()
    {
        using var well = Home(Program);
        using var notWell = TaskCardTests.WithoutContext(() => new HomeViewModel([], notice: "Its data cannot be read."));
        Assert.Equal((false, true), (well.MustBeSeen, notWell.MustBeSeen));
    }

    private HomeViewModel Home(string running) =>
        TaskCardTests.WithoutContext(() => new HomeViewModel([], addTask: _ => { }, start: Start(running)));

    private SettingsViewModel Settings(string running = Program, Action? open = null) => new(_scheduler, start: Start(running), openStart: open);

    private StartWithWindows Start(string running) => new(_entry, Program, running, _there.Contains);
}
