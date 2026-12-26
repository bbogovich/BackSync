namespace BackSync.Core.Tests;

/// <summary>R-SAF-003 with folders, drives and a NAS that exist only in memory.</summary>
public sealed class FolderPairsTests : IDisposable
{
    private readonly MemoryPlaces _folders = new();
    private readonly MemoryStore _store = new();
    private readonly FakeLetters _letters = new();
    private readonly FakePartitions _partitions = new();
    private readonly PlaceRegistry _places;
    private readonly FolderPairs _pairs;

    public FolderPairsTests()
    {
        // N: is the share \\nas\docs. Of W: Windows knows only that it leads to another computer.
        _letters.Network["N:"] = @"\\nas\docs";
        _letters.Network["W:"] = null;
        _partitions.Connected.Add(new Partition(@"E:\", "Home", "P1", "H1", null, "NTFS", 4));
        _ = _folders[@"E:\"];
        _places = new PlaceRegistry(
            _store, _folders, _folders, _letters,
            new DriveRegistry(_store, _partitions, _folders, _folders, TimeProvider.System), TimeProvider.System);
        _pairs = new FolderPairs(_store, _places);
    }

    public void Dispose() => _store.Dispose();

    /// <summary>R-SAF-003.TC-1 (C1 to C5): "same", "backup" and "checkpoint" stand for tasks; the last one is new.</summary>
    [Theory]
    [InlineData(@"backup N:\Letters > \\nas\docs\Letters", PlaceRefusal.AlreadyUsed)]
    [InlineData(@"backup C:\Docs > C:\Docs\Backup", PlaceRefusal.Overlaps)]
    [InlineData(@"same C:\Docs\Letters > C:\Docs", PlaceRefusal.Overlaps)]
    [InlineData(@"backup C:\Docs > E:\Backup; backup C:\Music > E:\Backup", PlaceRefusal.UsedByTask)]
    [InlineData(@"backup C:\Docs > E:\Backup; backup C:\Music > E:\Backup\Music", PlaceRefusal.UsedByTask)]
    [InlineData(@"same C:\Docs > \\nas\docs\Letters; backup C:\Music > \\nas\docs\Letters", PlaceRefusal.UsedByTask)]
    [InlineData(@"same C:\A > D:\B; same D:\B > E:\C", null)]
    [InlineData(@"same C:\A > D:\B; same D:\B > E:\C; same E:\C > C:\A", PlaceRefusal.Circle)]
    [InlineData(@"same C:\Docs > \\nas\docs\Letters; backup \\nas\docs\Letters > E:\Nas", null)]
    [InlineData(@"same C:\Docs > \\nas\docs\Letters; checkpoint N:\Letters > E:\Nas", null)]
    [InlineData(@"backup C:\Docs > E:\", PlaceRefusal.WholeDrive)]
    [InlineData(@"backup C:\Docs > N:\", PlaceRefusal.WholeDrive)]
    public void EachArrangementGetsItsAnswer(string tasks, PlaceRefusal? reason) => Judge(tasks, reason);

    /// <summary>R-SAF-003.TC-2 (C6, C7, V1): the order does not matter, and no kind of task closes a circle.</summary>
    [Theory]
    [InlineData(@"backup C:\Docs > E:\Backup; same C:\Music > E:\Backup", PlaceRefusal.UsedByTask)]
    [InlineData(@"backup C:\Docs > E:\Backup; same E:\Backup\Docs > C:\Music", PlaceRefusal.UsedByTask)]
    [InlineData(@"backup C:\Docs > E:\Backup; checkpoint C:\Music > E:\Backup", PlaceRefusal.UsedByTask)]
    [InlineData(@"checkpoint C:\Docs > E:\Saved; backup C:\Music > E:\Saved", PlaceRefusal.UsedByTask)]
    [InlineData(@"checkpoint C:\Docs > E:\Saved; checkpoint C:\Music > E:\Saved", null)]
    [InlineData(@"backup C:\A > D:\B; backup D:\B > C:\A", PlaceRefusal.Circle)]
    [InlineData(@"backup C:\A > D:\B; backup D:\B > E:\C; backup E:\C > C:\A", PlaceRefusal.Circle)]
    [InlineData(@"backup C:\A > D:\B\In; backup D:\B > C:\A\In", PlaceRefusal.Circle)]
    [InlineData(@"backup C:\A > D:\B; backup D:\B > E:\C", null)]
    [InlineData(@"same C:\A > D:\B; same C:\A\In > D:\B\In", PlaceRefusal.Circle)]
    [InlineData(@"same C:\A > D:\B; same C:\A\In > E:\C", null)]
    [InlineData(@"same C:\A > D:\B; same C:\A\In > E:\C; same D:\B\In > E:\C", PlaceRefusal.Circle)]
    [InlineData(@"backup C:\A > D:\B; same D:\X > C:\A; same D:\X > D:\Y", null)]
    [InlineData(@"backup C:\A > D:\Bee; backup C:\Music > D:\Bees", null)]
    public void TheOrderDoesNotMatterAndNoCircleCloses(string tasks, PlaceRefusal? reason) => Judge(tasks, reason);

    /// <summary>R-SAF-003.TC-3 (C1, C2): Windows names no address behind W:, but the folder there has the marker.</summary>
    [Theory]
    [InlineData(@"W:\Letters", @"W:\Letters", PlaceRefusal.UsedByTask)]
    [InlineData(@"W:\Letters", @"W:\Letters\In", PlaceRefusal.UsedByTask)]
    [InlineData(@"W:\2020\Letters", @"W:\2020", PlaceRefusal.UsedByTask)]
    [InlineData(@"W:\Letters", @"W:\Other", null)]
    public void AMarkerShowsAFolderUnderAnotherAddress(string marked, string chosen, PlaceRefusal? reason)
    {
        Add("known", @"backup C:\Docs > \\nas\docs\2020\Letters");
        _ = _folders[marked];
        _folders.Markers[marked] = _store.GetTasks()[0].Links[0].DestinationId;
        Make(@"C:\Music", chosen);

        Assert.Equal(reason, _pairs.Check("new", TaskPurpose.Backup, @"C:\Music", chosen)?.Reason);
    }

    /// <summary>R-SAF-003.TC-3 (C1): two folders without a marker are told apart once the first one has got its own.</summary>
    [Theory]
    [InlineData(@"W:\Letters", @"W:\Letters", PlaceRefusal.AlreadyUsed)]
    [InlineData(@"W:\Letters", @"W:\Letters\In", PlaceRefusal.Overlaps)]
    public void TheMarkerOfTheOriginalSettlesIt(string same, string chosen, PlaceRefusal reason)
    {
        const string Original = @"\\nas\docs\Letters";
        Make(Original, same, chosen);
        Assert.Null(_pairs.Check("new", TaskPurpose.Backup, Original, chosen));

        _folders.Markers[same] = _places.Choose(Original, TaskPurpose.Backup, PlaceSide.Source).Place!.Id;

        Assert.Equal(new FolderRefusal(reason), _pairs.Check("new", TaskPurpose.Backup, Original, chosen));
    }

    /// <summary>R-SAF-003.TC-3 (C2): the drive is known by itself, not by the letter it has today.</summary>
    [Fact]
    public void ADriveIsTheSameUnderAnotherLetter()
    {
        Add("known", @"backup C:\Docs > E:\Backup");
        _folders.MoveDrive(@"E:\", @"F:\");
        _partitions.Connected[0] = _partitions.Connected[0] with { Root = @"F:\" };
        Make(@"C:\Music", @"F:\Backup\Music", @"F:\Other");

        Assert.Equal(
            new FolderRefusal(PlaceRefusal.UsedByTask, Task: "known"),
            _pairs.Check("new", TaskPurpose.Backup, @"C:\Music", @"F:\Backup\Music"));
        Assert.Null(_pairs.Check("new", TaskPurpose.Backup, @"C:\Music", @"F:\Other"));
    }

    /// <summary>R-SAF-003.TC-4 (C5): a share is whole behind a letter too, a folder behind a letter is not.</summary>
    [Theory]
    [InlineData(@"E:\", "Photos", @"E:\Photos")]
    [InlineData(@"D:\", "Photos", @"D:\Photos")]
    [InlineData(@"\\nas\docs\", "Photos", @"\\nas\docs\Photos")]
    [InlineData(@"N:\", "Photos", @"N:\Photos")]
    [InlineData(@"W:\", "Photos", @"W:\Photos")]
    [InlineData(@"E:\", "Who? Me", @"E:\BackSync")]
    [InlineData("/", "Photos", "/Photos")]
    public void AFolderOnTheDriveIsSuggested(string destination, string name, string suggestion)
    {
        Make(@"C:\Docs", destination);

        Assert.Equal(
            new FolderRefusal(PlaceRefusal.WholeDrive, Suggestion: suggestion),
            _pairs.Check(name, TaskPurpose.Backup, @"C:\Docs", destination));
    }

    [Fact]
    public void AFolderBehindALetterIsNoWholeShareAndTheOriginalMayBeAWholeDrive()
    {
        _letters.Network["M:"] = @"\\nas\docs\Letters";
        Make(@"M:\", @"\\nas\docs\Letters", @"E:\");

        Assert.Null(_pairs.Check("new", TaskPurpose.Backup, @"E:\", @"M:\"));
    }

    /// <summary>What cannot be opened, or is on a drive that is not certain, cannot be judged.</summary>
    [Fact]
    public void AFolderThatCannotBeJudgedIsRefused()
    {
        Make(@"C:\Docs");

        Assert.Equal(
            new FolderRefusal(PlaceRefusal.CannotOpen), _pairs.Check("new", TaskPurpose.Backup, @"C:\Docs", @"E:\Missing"));
        Assert.Equal(
            new FolderRefusal(PlaceRefusal.CannotOpen, PlaceSide.Source),
            _pairs.Check("new", TaskPurpose.Backup, @"C:\Missing", @"C:\Docs"));
    }

    /// <summary>Adds all tasks but the last, and checks what is said about that one, and that saying it writes nothing.</summary>
    private void Judge(string tasks, PlaceRefusal? reason)
    {
        var all = tasks.Split("; ");
        foreach (var known in all[..^1])
        {
            Add(known, known);
        }

        var (purpose, original, destination) = Parse(all[^1]);
        _folders.WrittenRoots.Clear();
        var places = _store.GetPlaces();

        var refusal = _pairs.Check("new", purpose, original, destination);

        Assert.Equal(reason, refusal?.Reason);
        Assert.Equal(reason is PlaceRefusal.UsedByTask or PlaceRefusal.Circle, all.Contains(refusal?.Task));
        Assert.Empty(_folders.WrittenRoots);
        Assert.Equal(places, _store.GetPlaces());
    }

    /// <summary>Stores a task, which must itself be accepted.</summary>
    private void Add(string name, string task)
    {
        var (purpose, original, destination) = Parse(task);
        Assert.Null(_pairs.Check(name, purpose, original, destination));
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), name, purpose, TaskMode.OnRequest, null, 30, [], false,
            _places.Choose(original, purpose, PlaceSide.Source).Place!.Id,
            [new Link(Guid.NewGuid(), _places.Choose(destination, purpose, PlaceSide.Destination).Place!.Id, 7, default)]));
    }

    private (TaskPurpose Purpose, string Original, string Destination) Parse(string task)
    {
        var (purpose, folders) = (task.Split(' ')[0], task[(task.IndexOf(' ') + 1)..].Split(" > "));
        Make(folders);
        return (Enum.Parse<TaskPurpose>(purpose, ignoreCase: true), folders[0], folders[1]);
    }

    /// <summary>A folder behind N: is there under its address too.</summary>
    private void Make(params string[] folders)
    {
        foreach (var folder in folders)
        {
            _ = _folders[folder.Length > 3 ? folder.TrimEnd('\\') : folder];
            if (folder.StartsWith("N:", StringComparison.Ordinal))
            {
                _ = _folders[(@"\\nas\docs" + folder[2..]).TrimEnd('\\')];
            }
        }
    }
}
