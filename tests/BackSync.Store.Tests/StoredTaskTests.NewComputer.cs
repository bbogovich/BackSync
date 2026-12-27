using System.Text.Json.Nodes;
using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>R-DAT-001.C4 to C6: the copy of the settings on a drive, and loading it on another computer.</summary>
public sealed partial class StoredTaskTests
{
    private readonly SettingsFiles _copies = new();

    private SettingsCopies CopiesOf(World world, string computer = "OLD", ISettingsFiles? files = null) =>
        new(world.Store, world.Drives, world.Work, files ?? _copies, world.Time, computer);

    private SettingsLoader LoaderOf(World world) =>
        new(world.Store, world.Places, world.Drives, world.Work, new PlaceFolders(), _copies, world.Time);

    private static readonly Dictionary<Guid, string> Nothing = [];

    private static IReadOnlyList<string> SettingsOn(string root) =>
        [.. Directory.GetFiles(Path.Combine(root, ".backsync-drive"), "settings-*").Order(StringComparer.Ordinal)];

    /// <summary>The old computer has a backup of its Docs on the drive, and its copy of the settings is there.</summary>
    private (Partitions Partitions, string Home, string Original, string Backup) OldComputer(
        TaskPurpose purpose = TaskPurpose.Backup, Action<World, Partitions>? also = null)
    {
        var (partitions, home) = Drives();
        var (original, backup) = (Path.Combine(Folder, "Old", "Docs"), Path.Combine(home, "Docs"));
        Directory.CreateDirectory(original);
        Directory.CreateDirectory(backup);
        File.WriteAllText(Path.Combine(original, "a.txt"), "a");
        File.WriteAllText(Path.Combine(original, "secret plan.txt"), "b");
        using var old = new World(Folder, partitions: partitions, data: "old");
        var task = old.Start(purpose, original, backup, keepDays: 90);
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        also?.Invoke(old, partitions);
        CopiesOf(old).Look();
        return (partitions, home, original, backup);
    }

    [Fact]
    public void ACopyOfTheTasksIsOnTheBackupDriveAndSaysNothingAboutFiles()
    {
        var (_, home, original, _) = OldComputer();

        var text = File.ReadAllText(Assert.Single(SettingsOn(home)));

        Assert.Contains("\"Docs\"", text, StringComparison.Ordinal);
        Assert.Contains(original, text, StringComparison.Ordinal);
        Assert.Contains("\"OLD\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("secret plan", text, StringComparison.Ordinal);
        Assert.DoesNotContain("a.txt", text, StringComparison.Ordinal);
        Assert.Equal(["drive.json"], Directory.GetFiles(Path.Combine(home, ".backsync-drive")).Select(f => Path.GetFileName(f)!).Where(n => !n.StartsWith("settings-", StringComparison.Ordinal)));
    }

    [Fact]
    public void TheCopyIsWrittenAgainOnlyAfterAChange()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        var task = world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs"));
        _ = world.Drives.Look();
        var files = new CountedFiles(_copies);
        var copies = CopiesOf(world, files: files);

        copies.Look();
        copies.Look();
        CopiesOf(world, files: files).Look(); // after a restart
        Assert.Equal(1, files.Written);

        SetPaused(task, true);
        world.Store.ChangeSettings(s => s with { PausedSinceUtc = DateTime.UtcNow }); // not in the copy
        copies.Look();
        Assert.Equal(1, files.Written);

        LeaveOut(world.Store, "*.iso");
        copies.Look();
        Assert.Equal(2, files.Written);
    }

    /// <summary>R-PLC-004.C5: a drive that Windows has let go is not touched, and gets the copy when it is back.</summary>
    [Fact]
    public void NothingIsWrittenOnADriveThatWasLetGo()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        _ = world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs"));
        var copies = CopiesOf(world);
        Assert.True(world.Drives.LetGo([home], () => true));

        copies.Look();
        Assert.Empty(SettingsOn(home));

        var partition = partitions.Connected[0];
        partitions.Connected.Clear();
        _ = world.Drives.Look();
        copies.Look();
        Assert.Empty(SettingsOn(home));

        partitions.Connected.Add(partition);
        _ = world.Drives.Look();
        copies.Look();
        Assert.Single(SettingsOn(home));
    }

    [Fact]
    public void ACopyThatCannotBeWrittenLeavesTheOneBeforeAndIsTriedAgainLater()
    {
        var (partitions, home) = Drives();
        var time = new Clock();
        using var world = new World(Folder, partitions: partitions, time: time);
        _ = world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs"));
        _ = world.Drives.Look();
        var files = new CountedFiles(_copies);
        var copies = CopiesOf(world, files: files);
        var failures = 0;
        copies.Failed += _ => failures++;
        copies.Look();
        var before = File.ReadAllText(SettingsOn(home)[0]);

        files.Fails = true;
        LeaveOut(world.Store, "*.iso");
        copies.Look();
        copies.Look();
        Assert.Equal((1, before), (failures, File.ReadAllText(SettingsOn(home)[0])));

        files.Fails = false;
        time.Now += TimeSpan.FromHours(2);
        copies.Look();
        Assert.Contains("*.iso", File.ReadAllText(SettingsOn(home)[0]), StringComparison.Ordinal);
    }

    [Fact]
    public void EachComputerHasAFileOfItsOwnAndSoHasOneThatWasCopiedWithItsSettings()
    {
        var (partitions, home, _, _) = OldComputer();
        var old = SettingsOn(home)[0];
        var before = File.ReadAllText(old);
        CopyFolder(Path.Combine(Folder, "old"), Path.Combine(Folder, "clone"));

        using var clone = new World(Folder, partitions: partitions, data: "clone");
        _ = clone.Drives.Look();
        LeaveOut(clone.Store, "*.iso");
        CopiesOf(clone, "NEW").Look();

        Assert.Equal(2, SettingsOn(home).Count);
        Assert.Equal(before, File.ReadAllText(old));
        Assert.Equal(["NEW", "OLD"], LoaderOf(clone).Find().Select(o => o.Computer).Order(StringComparer.Ordinal));
    }

    /// <summary>TC-2: the tasks arrive paused, one asks for its folder, and an empty original removes nothing.</summary>
    [Fact]
    public void ALoadedBackupWithAnEmptyOriginalRemovesNothingBeforeTheUserSaysSo()
    {
        var (partitions, home, original, backup) = OldComputer();
        Directory.Move(original, original + " gone");
        var before = Contents(backup);
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);

        var offer = Assert.Single(loader.Find());
        Assert.Equal(("OLD", "HOME", null, false), (offer.Computer, offer.Drive, offer.Problem, offer.IsOwn));
        var plan = loader.Plan(offer);
        Assert.Equal(["Docs"], plan.New);
        Assert.Empty(world.Store.GetTasks());
        var missing = Assert.Single(plan.Folders, f => f.FoundAt is null);
        Assert.Equal((original, true, false), (missing.Address, missing.IsOriginal, missing.IsLookedForLater));
        Assert.Equal(backup, Assert.Single(plan.Folders, f => f.FoundAt is not null).FoundAt);

        // Loaded without its folder it waits for it.
        var task = Assert.Single(loader.Load(plan, Nothing).Loaded);
        Assert.Equal((true, 90, false), (task.Paused, task.KeepDays, task.Links[0].Matched));
        Assert.Equal(PlaceState.Away, world.Places.Look(task.SourceId).State);

        // Then an empty folder is shown for it, and it is continued.
        var empty = Path.Combine(Folder, "New", "Docs");
        Directory.CreateDirectory(empty);
        plan = loader.Plan(loader.Find()[0]);
        Assert.Equal((0, 1), (plan.New.Count, plan.Known.Count));
        Assert.Single(loader.Load(plan, new Dictionary<Guid, string> { [missing.Id] = empty }).Loaded);
        var stored = Assert.Single(world.Tasks());
        Assert.True(stored.Task.Paused);
        stored.DeleteExpired();
        SetPaused(stored, false);
        var result = stored.RunOne(null, CancellationToken.None);

        Assert.Equal(RunOutcome.Held, result.Outcome);
        Assert.Equal(before, Contents(backup));
    }

    /// <summary>The copies on the drive are newer or other than the files of the new computer: it asks as well.</summary>
    [Fact]
    public void ALoadedBackupAsksBeforeItReplacesWhatIsOnTheDrive()
    {
        var (partitions, _, original, backup) = OldComputer();
        File.WriteAllText(Path.Combine(original, "a.txt"), "an older version of a");
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);
        Assert.Single(loader.Load(loader.Plan(loader.Find()[0]), Nothing).Loaded);
        var stored = Assert.Single(world.Tasks());
        SetPaused(stored, false);

        Assert.Equal(RunOutcome.Held, stored.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal("a", File.ReadAllText(Path.Combine(backup, "a.txt")));
    }

    /// <summary>What the old computer knew about both folders is not taken for the truth: nothing counts as deleted.</summary>
    [Fact]
    public void ALoadedTaskThatKeepsFoldersTheSameBeginsWithAFirstMatch()
    {
        var (partitions, _, original, backup) = OldComputer(TaskPurpose.Same);
        File.Delete(Path.Combine(original, "a.txt"));
        File.WriteAllText(Path.Combine(original, "secret plan.txt"), "something else");
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);
        Assert.Single(loader.Load(loader.Plan(loader.Find()[0]), Nothing).Loaded);
        var stored = Assert.Single(world.Tasks());
        Assert.False(stored.Task.Links[0].Matched);
        SetPaused(stored, false);
        _ = stored.Run(null, CancellationToken.None);

        Assert.Equal("a", File.ReadAllText(Path.Combine(backup, "a.txt")));
        Assert.Equal("b", File.ReadAllText(Path.Combine(backup, "secret plan.txt")));
        Assert.Equal("something else", File.ReadAllText(Path.Combine(original, "secret plan.txt")));
    }

    /// <summary>Loading twice changes nothing, and a task that was loaded and ran is never touched again.</summary>
    [Fact]
    public void WhatIsHereAlreadyStaysAsItIs()
    {
        var (partitions, home, original, _) = OldComputer();
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);
        var first = Assert.Single(loader.Load(loader.Plan(loader.Find()[0]), Nothing).Loaded);
        var stored = Assert.Single(world.Tasks());
        SetPaused(stored, false);
        Assert.Equal(RunOutcome.Complete, stored.RunOne(null, CancellationToken.None).Outcome);
        var before = System.Text.Json.JsonSerializer.Serialize(world.Store.GetTasks());

        var plan = loader.Plan(loader.Find()[0]);
        Assert.Equal((0, 1, 0), (plan.New.Count, plan.Known.Count, plan.Folders.Count));
        Assert.Empty(loader.Load(plan, new Dictionary<Guid, string> { [Guid.NewGuid()] = original }).Loaded);
        Assert.Equal(before, System.Text.Json.JsonSerializer.Serialize(world.Store.GetTasks()));

        // Its identity is another one than on the old computer, whose own copy is still there.
        CopiesOf(world, "NEW").Look();
        Assert.Equal(2, SettingsOn(home).Count);
        Assert.DoesNotContain(first.Id.ToString(), File.ReadAllText(SettingsOn(home).First(f => File.ReadAllText(f).Contains("\"OLD\"", StringComparison.Ordinal))), StringComparison.Ordinal);
    }

    /// <summary>A task of this computer that has the same backup folder stays, and the loaded one is not stored.</summary>
    [Fact]
    public void ATaskThatWouldWriteWhereAnotherDoesIsNotLoaded()
    {
        var (partitions, _, _, backup) = OldComputer();
        using var world = new World(Folder, partitions: partitions, data: "new");
        var own = world.Start(TaskPurpose.Backup, Path.Combine(Folder, "Mine"), backup, name: "Mine");
        LeaveOut(world.Store, "*.bak");
        var places = world.Store.GetPlaces().Count;
        var loader = LoaderOf(world);

        var plan = loader.Plan(loader.Find()[0]);
        var load = loader.Load(plan, Nothing);

        Assert.False(plan.BringsRules);
        Assert.Empty(load.Loaded);
        Assert.Equal(("Docs", PlaceRefusal.UsedByTask, "Mine"), (load.NotLoaded[0].Task, load.NotLoaded[0].Refusal.Reason, load.NotLoaded[0].Refusal.Task));
        Assert.Equal(own.Task.Id, Assert.Single(world.Store.GetTasks()).Id);
        Assert.Equal(places, world.Store.GetPlaces().Count);
        Assert.Equal(["*.bak"], world.Store.GetSettings().LeaveOut.Names);
    }

    /// <summary>A folder that cannot be used is named, and nothing at all is loaded or marked.</summary>
    [Fact]
    public void AShownFolderThatIsRefusedLeavesEverythingAsItWas()
    {
        var (partitions, _, original, _) = OldComputer();
        Directory.Move(original, original + " gone");
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);
        var plan = loader.Plan(loader.Find()[0]);
        var missing = plan.Folders.Single(f => f.FoundAt is null).Id;

        var load = loader.Load(plan, new Dictionary<Guid, string> { [missing] = Path.Combine(Folder, "nowhere") });

        Assert.Equal((missing, PlaceRefusal.CannotOpen), (load.RefusedFolder, load.Refusal));
        Assert.Empty(world.Store.GetTasks());
        Assert.Empty(world.Store.GetPlaces());
    }

    /// <summary>A drive that is not connected becomes known by its marker and serial number when it is.</summary>
    [Fact]
    public void ABackupOnADriveThatIsAwayIsFoundWhenTheDriveComes()
    {
        var second = "";
        var (partitions, _, original, _) = OldComputer(also: (old, connected) =>
        {
            second = AddDrive(connected, "Office", "P2");
            Assert.Null(old.Tasks()[0].AddDestination(second));
            _ = old.Drives.Look();
        });
        var office = partitions.Connected[1];
        partitions.Connected.Remove(office);
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);

        var plan = loader.Plan(loader.Find()[0]);
        Assert.Equal(@"Office\Docs", Assert.Single(plan.Folders, f => f.FoundAt is null).Address);
        var task = Assert.Single(loader.Load(plan, Nothing).Loaded);
        Assert.Equal(PlaceState.Away, world.Places.Look(task.Links[1].DestinationId).State);

        partitions.Connected.Add(office);
        Assert.Equal(second, world.Places.Look(task.Links[1].DestinationId).Path);
        Assert.Equal(original, world.Places.Look(task.SourceId).Path);
    }

    /// <summary>C6: also what the old computer has set aside stays until the loaded task has run.</summary>
    [Fact]
    public void ALoadedTaskDoesNotEmptyRecentlyRemoved()
    {
        var (partitions, _, original, backup) = OldComputer(also: (old, _) =>
        {
            File.WriteAllText(Path.Combine(Folder, "Old", "Docs", "a.txt"), "a changed");
            Assert.Equal(1, old.Tasks()[0].RunOne(null, CancellationToken.None).Replaced);
        });
        using var world = new World(Folder, partitions: partitions, data: "new", time: new Clock { Now = DateTimeOffset.UtcNow.AddDays(400) });
        var loader = LoaderOf(world);
        Assert.Single(loader.Load(loader.Plan(loader.Find()[0]), Nothing).Loaded);

        world.Tasks()[0].DeleteExpired();

        Assert.Single(world.Mover.SetAside.List(backup));
        Assert.True(Directory.Exists(original));
    }

    /// <summary>One mistake, and nothing of the copy is used.</summary>
    [Theory]
    [InlineData("$.format", "2", SettingsProblem.Newer)]
    [InlineData("$.format", "0", SettingsProblem.Damaged)]
    [InlineData("$.tasks", "null", SettingsProblem.Damaged)]
    [InlineData("$.computerId", "\"6f9619ff-8b86-d011-b42d-00c04fc964ff\"", SettingsProblem.Damaged)]
    [InlineData("$.keepDays", "-1", SettingsProblem.Damaged)]
    [InlineData("$.leaveOut.names", "[\"*\"]", SettingsProblem.Damaged)]
    [InlineData("$.leaveOut.names", "[null]", SettingsProblem.Damaged)]
    [InlineData("$.drives", "[]", SettingsProblem.Damaged)]
    [InlineData("$.places", "[]", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].name", "\"\"", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].purpose", "\"wipe\"", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].purpose", "7", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].keepDays", "2147483647", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].destinations", "[]", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].destinations", "[null]", SettingsProblem.Damaged)]
    [InlineData("$.tasks[0].repeat", "\"week\"", SettingsProblem.Damaged)]
    [InlineData("drive", @"""..\\..\\Windows""", SettingsProblem.Damaged)]
    [InlineData("drive", @"""C:\\Windows""", SettingsProblem.Damaged)]
    [InlineData("drive", @"""\\Windows""", SettingsProblem.Damaged)]
    [InlineData("drive", @"""Docs\\.backsync""", SettingsProblem.Damaged)]
    [InlineData("computer", @"""\\\\evil\\share""", SettingsProblem.Damaged)]
    [InlineData("computer", @"""\\\\?\\C:\\Docs""", SettingsProblem.Damaged)]
    [InlineData("computer", @"""//evil/share""", SettingsProblem.Damaged)]
    [InlineData("computer", @"""C:\\Docs\\..\\Windows""", SettingsProblem.Damaged)]
    [InlineData("computer", @"""C:Docs""", SettingsProblem.Damaged)]
    [InlineData("computer", @"""C:\\Docs\u202Egpj""", SettingsProblem.Damaged)]
    public void ACopyWithAMistakeIsRefusedAsAWhole(string where, string value, SettingsProblem expected)
    {
        var (partitions, home, _, _) = OldComputer();
        var file = SettingsOn(home)[0];
        var json = JsonNode.Parse(File.ReadAllText(file))!;
        var place = json["places"]!.AsArray().FirstOrDefault(p => (string?)p!["kind"] == where);
        if (place is not null)
        {
            place["location"] = JsonNode.Parse(value);
        }
        else
        {
            var names = where[2..].Replace("[0]", ".0", StringComparison.Ordinal).Split('.');
            var node = json;
            foreach (var name in names[..^1])
            {
                node = (int.TryParse(name, out var index) ? node[index] : node[name])!;
            }

            node[names[^1]] = JsonNode.Parse(value);
        }

        File.WriteAllText(file, json.ToJsonString());
        AssertRefused(partitions, expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"format\":1}")]
    public void ATextThatIsNoCopyIsRefused(string text)
    {
        var (partitions, home, _, _) = OldComputer();
        File.WriteAllText(SettingsOn(home)[0], text);
        AssertRefused(partitions, SettingsProblem.Damaged);
    }

    [Fact]
    public void ACopyCutOffAnywhereIsRefused()
    {
        var (_, home, _, _) = OldComputer();
        var text = File.ReadAllText(SettingsOn(home)[0]);
        for (var length = 0; length < text.Length; length += 7)
        {
            Assert.Equal((null, SettingsProblem.Damaged), CopiedSettings.Read(text[..length]));
        }

        Assert.NotNull(CopiedSettings.Read(text).Copy);
    }

    private void AssertRefused(Partitions partitions, SettingsProblem expected)
    {
        using var world = new World(Folder, partitions: partitions, data: "new");
        var loader = LoaderOf(world);
        var offer = Assert.Single(loader.Find());
        Assert.Equal(expected, offer.Problem);
        Assert.Throws<ArgumentException>(() => loader.Plan(offer));
        Assert.Empty(world.Store.GetPlaces());
    }

    private static void SetPaused(StoredTask task, bool isPaused) => task.Change(t => t with { Paused = isPaused });

    private static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }
    }

    private sealed class CountedFiles(ISettingsFiles files) : ISettingsFiles
    {
        public int Written { get; private set; }

        public bool Fails { get; set; }

        public IReadOnlyList<SettingsFile> Read(string root) => files.Read(root);

        public void Write(string root, Guid computerId, string text)
        {
            if (Fails)
            {
                throw new IOException("full");
            }

            files.Write(root, computerId, text);
            Written++;
        }
    }
}
