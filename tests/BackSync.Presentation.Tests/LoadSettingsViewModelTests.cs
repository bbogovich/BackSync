using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-SET-01 and R-DAT-001.C5, C6: the settings of an old computer are found on a drive and loaded.</summary>
public sealed class LoadSettingsViewModelTests : IDisposable
{
    private const string Original = @"C:\Old\Docs";
    private const string Backup = @"E:\Docs";

    private readonly MemoryPlaces _folders = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakeTime _time = new(TaskCardTests.Now);
    private readonly Copies _copies = new();
    private readonly List<Computer> _computers = [];
    private readonly List<IReadOnlyList<SyncTask>> _loaded = [];
    private readonly Computer _new;
    private string? _picked;

    public LoadSettingsViewModelTests()
    {
        _partitions.Connected.Add(new Partition(@"E:\", "Elements", "P1", "H1", null, "NTFS", 4));
        foreach (var folder in new[] { @"E:\", Original, Backup })
        {
            _ = _folders[folder];
        }

        _new = Make();
    }

    public void Dispose() => _computers.ForEach(c => c.Store.Dispose());

    [Fact]
    public async Task WithoutACopyTheUserIsToldWhatToDo()
    {
        var model = await Open();

        Assert.Equal((Texts.LoadNone, false, false), (model.Note, model.HasOffers, model.LoadCommand.CanExecute(null)));

        OldComputer();
        model.LookAgainCommand.Execute(null);
        await model.Working;
        Assert.Equal((null, true), (model.Note, model.HasOffers));
    }

    /// <summary>TC-2: the only copy is chosen already; its tasks arrive paused.</summary>
    [Fact]
    public async Task TheTasksOfTheOldComputerAreLoaded()
    {
        OldComputer();
        var model = await Open();

        var offer = Assert.Single(model.Offers!.Items);
        Assert.StartsWith("OLD · ", offer.Text, StringComparison.Ordinal);
        Assert.Contains("“Elements”", offer.About, StringComparison.Ordinal);
        Assert.True(offer.IsChosen);
        Assert.Contains("“Docs”", model.TasksText, StringComparison.Ordinal);
        Assert.Equal([Original, @"Elements\Docs"], model.Folders.Select(f => f.Address).Order(StringComparer.Ordinal));
        Assert.All(model.Folders, f => Assert.StartsWith("Found: ", f.State, StringComparison.Ordinal));
        Assert.Empty(_new.Store.GetTasks());

        model.LoadCommand.Execute(null);
        await model.Working;

        Assert.True(Assert.Single(_new.Store.GetTasks()).Paused);
        Assert.Equal("Docs", Assert.Single(Assert.Single(_loaded)).Name);
        Assert.True(model.IsDone);
        Assert.Contains("“Docs”", Assert.Single(model.Results), StringComparison.Ordinal);
        Assert.False(model.LoadCommand.CanExecute(null));
    }

    /// <summary>C5: a folder that is not here is asked for, and one that cannot be used is named where it was chosen.</summary>
    [Fact]
    public async Task AFolderThatIsNotFoundCanBeChosen()
    {
        OldComputer();
        _folders.Remove(Original);
        var model = await Open();
        var row = Assert.Single(model.Folders, f => f.Address == Original);
        Assert.Equal(Texts.LoadFolderMissing, row.State);
        Assert.Contains("“Docs”", row.TasksText, StringComparison.Ordinal);

        row.ChooseCommand.Execute(null); // cancelled
        Assert.Equal(Texts.LoadFolderMissing, row.State);

        _picked = @"C:\Nowhere";
        row.ChooseCommand.Execute(null);
        Assert.Contains(_picked, row.State, StringComparison.Ordinal);
        model.LoadCommand.Execute(null);
        await model.Working;
        Assert.Contains(_picked, row.Problem, StringComparison.Ordinal);
        Assert.False(model.IsDone);
        Assert.Empty(_new.Store.GetTasks());

        _ = _folders[_picked = @"C:\New\Docs"];
        row.ChooseCommand.Execute(null);
        Assert.Null(row.Problem);
        model.LoadCommand.Execute(null);
        await model.Working;
        Assert.True(model.IsDone);
        Assert.Contains(_new.Store.GetPlaces(), p => p.Location == _picked);
    }

    /// <summary>S1: without its folder a task waits, and the folder can be shown when the copy is loaded again.</summary>
    [Fact]
    public async Task AFolderCanBeShownLater()
    {
        OldComputer();
        _folders.Remove(Original);
        var model = await Open();
        model.LoadCommand.Execute(null);
        await model.Working;
        Assert.Contains(Texts.LoadedWaits, model.Results);

        model = await Open();
        Assert.Null(model.TasksText);
        Assert.Contains("“Docs”", model.KnownText, StringComparison.Ordinal);
        Assert.False(model.LoadCommand.CanExecute(null)); // nothing would change
        _ = _folders[_picked = @"C:\New\Docs"];
        model.Folders.Single(f => f.Address == Original).ChooseCommand.Execute(null);
        Assert.True(model.LoadCommand.CanExecute(null));
        model.LoadCommand.Execute(null);
        await model.Working;

        Assert.Single(_new.Store.GetTasks());
        Assert.Equal(2, _loaded.Count);
    }

    /// <summary>C8 in the same way for a copy: one that is damaged or newer is named and cannot be chosen.</summary>
    [Fact]
    public async Task ACopyThatCannotBeUsedIsNamed()
    {
        _copies.Write(@"E:\", Guid.NewGuid(), "{ not whole");
        _copies.Write(@"E:\", Guid.NewGuid(), """{"format": 99}""");
        var model = await Open();

        Assert.False(model.HasOffers);
        Assert.Equal(2, model.Unusable.Count);
        Assert.All(model.Unusable, u => Assert.Contains("“Elements”", u, StringComparison.Ordinal));
        Assert.Equal(2, model.Unusable.Distinct().Count());
        Assert.False(model.LoadCommand.CanExecute(null));
    }

    /// <summary>What this computer leaves out is not changed behind the back of its own tasks.</summary>
    [Fact]
    public async Task OtherNamesAreSaidAndNotTaken()
    {
        OldComputer(s => s with { LeaveOut = s.LeaveOut.With("*.iso") });
        var model = await Open();
        Assert.Contains("*.iso", model.NamesText, StringComparison.Ordinal);
        Assert.Contains("too", model.NamesText, StringComparison.Ordinal);

        _ = _folders[@"C:\Mine"];
        _ = _folders[@"E:\Mine"];
        _new.Start("Mine", @"C:\Mine", @"E:\Mine");
        model = await Open();
        Assert.Contains("*.iso", model.NamesText, StringComparison.Ordinal);
        Assert.Contains("not", model.NamesText, StringComparison.Ordinal);
    }

    /// <summary>A task that cannot work beside one of this computer is named with the reason.</summary>
    [Fact]
    public async Task ATaskThatIsNotLoadedIsNamed()
    {
        OldComputer();
        _ = _folders[@"C:\Mine"];
        _new.Start("Mine", @"C:\Mine", Backup);
        var model = await Open();

        model.LoadCommand.Execute(null);
        await model.Working;

        var result = Assert.Single(model.Results);
        Assert.Contains("“Docs” was not loaded", result, StringComparison.Ordinal);
        Assert.Contains("“Mine”", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhatCannotBeStoredIsSaid()
    {
        OldComputer();
        var model = await Open();
        _new.Store.BeforeWrite = () => throw new IOException("made up");

        model.LoadCommand.Execute(null);
        await model.Working;

        Assert.Equal((Texts.LoadFailedProblem.Text, false), (model.Problem, model.IsDone));
        Assert.True(model.LoadCommand.CanExecute(null));
        Assert.Empty(Assert.Single(_loaded)); // so that what did arrive is shown
    }

    private async Task<LoadSettingsViewModel> Open()
    {
        var model = new LoadSettingsViewModel(_new.Loader, _ => _picked, _loaded.Add, _time);
        await model.Working;
        return model;
    }

    private void OldComputer(Func<AppSettings, AppSettings>? change = null)
    {
        var old = Make();
        old.Start("Docs", Original, Backup);
        old.Store.ChangeSettings(change ?? (s => s));
        _ = old.Drives.Questions(); // looks at the drives
        new SettingsCopies(old.Store, old.Drives, old.Work, _copies, _time, "OLD").Look();
    }

    private Computer Make()
    {
        var store = new MemoryStore();
        var drives = new DriveRegistry(store, _partitions, _folders, _folders, _time);
        var places = new PlaceRegistry(store, _folders, _folders, new FakeLetters(), drives, _time);
        var work = new DriveWork(drives, new FakeRemoval([]), _time);
        var computer = new Computer(
            store, drives, work,
            new TaskSetup(store, places, drives, work, _folders, new SyncEngine(_folders, _folders, new FakeRoom(() => null, _ => null), _time), _time),
            new SettingsLoader(store, places, drives, work, _folders, _copies, _time));
        _computers.Add(computer);
        return computer;
    }

    private sealed record Computer(MemoryStore Store, DriveRegistry Drives, DriveWork Work, TaskSetup Setup, SettingsLoader Loader)
    {
        public void Start(string name, string original, string backup)
        {
            var drive = Setup.NewDriveOf(backup) is null ? null : new NewDrive("Elements", false);
            Assert.NotNull(Setup.Start(new TaskDraft(name, TaskPurpose.Backup, new(original), [new(backup, Drive: drive)])).Task);
        }
    }

    private sealed class Copies : ISettingsFiles
    {
        private readonly Dictionary<(string Root, Guid Computer), string> _all = [];

        public IReadOnlyList<SettingsFile> Read(string root) =>
            [.. _all.Where(f => f.Key.Root == root).Select(f => new SettingsFile(f.Key.Computer, f.Value))];

        public void Write(string root, Guid computerId, string text) => _all[(root, computerId)] = text;
    }
}
