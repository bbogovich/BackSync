namespace BackSync.Core.Tests;

/// <summary>R-UI-001 with folders, drives and a NAS that exist only in memory.</summary>
public sealed class TaskSetupTests : IDisposable
{
    private const string Photos = @"C:\Photos";
    private const string Nas = @"\\nas\documents\Photos";
    private const string Drive = @"E:\";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private readonly MemoryPlaces _folders = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakeLetters _letters = new();
    private readonly FakeTime _time = new(Noon);
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly SyncEngine _engine;
    private readonly TaskSetup _setup;
    private Scheduler? _scheduler;
    private string? _format;

    public TaskSetupTests()
    {
        _partitions.Connected.Add(new Partition(Drive, "Elements", "P1", "H1", null, "NTFS", 4));
        foreach (var folder in new[] { Photos, @"\\nas\documents", Nas, Drive })
        {
            _ = _folders[folder];
        }

        _folders[Photos]["one.jpg"] = new("one", Noon);
        var drives = new DriveRegistry(_store, _partitions, _folders, _folders, _time);
        _places = new PlaceRegistry(_store, _folders, _folders, _letters, drives, _time);
        _work = new DriveWork(drives, new FakeRemoval([]), _time);
        _engine = new SyncEngine(_folders, _folders, new FakeRoom(() => null, _ => _format), _time);
        _setup = new TaskSetup(
            _store, _places, drives, _work, _folders, _engine, _time);
    }

    public void Dispose()
    {
        _scheduler?.Dispose();
        _store.Dispose();
    }

    /// <summary>R-UI-001.TC-2 (C1, C6): everything but the start only looks.</summary>
    [Fact]
    public void NothingIsWrittenBeforeTheStart()
    {
        _folders[Nas]["two.jpg"] = new("two", Noon);
        var draft = Draft(TaskPurpose.Same, new ChosenFolder(Nas));

        Assert.Null(_setup.CheckOriginal(Photos));
        Assert.Null(_setup.Check(draft, draft.Destinations[0]));
        Assert.Equal(2, _setup.Measure(draft, draft.Destinations[0], default).Files);
        Assert.NotNull(_setup.Compare(draft, "NAS", null, default));
        Assert.Equal("Elements", _setup.NewDriveOf(Drive)?.Name);
        _ = _setup.Offers();

        AssertNothingWritten();
        Assert.Empty(_store.GetDrives());
    }

    /// <summary>R-CHK-001.C3: every checkpoint needs the whole room, also in a folder that holds the same files already.</summary>
    [Fact]
    public void ACheckpointNeedsTheWholeRoom()
    {
        foreach (var file in _folders[Photos])
        {
            _folders[Nas][file.Key] = file.Value;
        }

        var backup = Draft(TaskPurpose.Backup, new ChosenFolder(Nas));
        Assert.Equal(0, _setup.Measure(backup, backup.Destinations[0], default).Needed);
        var draft = backup with { Purpose = TaskPurpose.Checkpoint };
        var measure = _setup.Measure(draft, draft.Destinations[0], default);
        Assert.True(measure.Bytes > 0);
        Assert.Equal(measure.Bytes, measure.Needed);
    }

    /// <summary>R-CHK-002.C1: unless the user chooses a time, one is saved only when the user asks.</summary>
    [Fact]
    public void ACheckpointTaskRunsOnRequest()
    {
        _setup.Start(Draft(TaskPurpose.Checkpoint, new ChosenFolder(Nas)));
        var task = Assert.Single(_store.GetTasks());
        Assert.Equal((TaskPurpose.Checkpoint, TaskMode.OnRequest, null), (task.Purpose, task.Mode, task.Repeat));
    }

    /// <summary>R-CHK-002.C2. A time to repeat means nothing for the other tasks, which look for changes.</summary>
    [Fact]
    public void ACheckpointTaskThatRepeatsRunsByItself()
    {
        _setup.Start(Draft(TaskPurpose.Checkpoint, new ChosenFolder(Nas)) with { Repeat = RepeatEvery.Month });
        var task = Assert.Single(_store.GetTasks());
        Assert.Equal((TaskMode.Automatic, RepeatEvery.Month), (task.Mode, task.Repeat));
    }

    [Fact]
    public void ABackupHasNoTimeToRepeat()
    {
        _setup.Start(Draft(TaskPurpose.Backup, new ChosenFolder(Nas)) with { Repeat = RepeatEvery.Month });
        Assert.Null(Assert.Single(_store.GetTasks()).Repeat);
    }

    /// <summary>R-UI-001.TC-1 (C3): the task is as the summary said, and its folders are marked.</summary>
    [Fact]
    public void TheStartMakesTheTask()
    {
        var started = _setup.Start(Draft(
            TaskPurpose.Backup, new ChosenFolder(Nas), new ChosenFolder(@"E:\Photos", true, new NewDrive("Home drive", true)) { RemindDays = 45 }) with
        {
            KeepDays = 7, Mode = TaskMode.OnRequest,
        });

        Assert.Null(started.Refusal);
        var task = Assert.Single(_store.GetTasks());
        Assert.Equal((started.Task!.Id, "Photos", TaskPurpose.Backup, TaskMode.OnRequest, 7), (task.Id, task.Name, task.Purpose, task.Mode, task.KeepDays));
        Assert.Equal([7, 45], task.Links.Select(l => l.RemindDays));
        Assert.All(task.Links, l => Assert.False(l.Matched));
        Assert.Equal(("Home drive", true), (_store.GetDrives().Single().Name, _store.GetDrives().Single().OffSite));
        Assert.Equal([Photos, Nas, @"E:\Photos"], _folders.Markers.Keys);
    }

    /// <summary>SCR-TASK-01.E7, R-BAK-002.C5: a drive is added like one that was there from the start.</summary>
    [Fact]
    public void ADriveIsAddedToATask()
    {
        var task = Started();

        Assert.Null(_setup.Add(task, new ChosenFolder(@"E:\Photos", true, new NewDrive("Home drive", true))));

        Assert.Equal([7, 45], task.Task.Links.Select(l => l.RemindDays));
        Assert.True(_folders.IsPresent(@"E:\Photos"));
        Assert.Equal(("Home drive", true), (_store.GetDrives().Single().Name, _store.GetDrives().Single().OffSite));
    }

    /// <summary>A folder made for nothing is removed again, and one with no room for a file is known before that.</summary>
    [Fact]
    public void ADriveThatIsRefusedIsLeftAsItWas()
    {
        var task = Started();
        var chosen = new ChosenFolder(@"E:\Photos", true, new NewDrive("Home drive", true));
        _ = _folders[@"C:\"]; // its drive is there
        _folders[Photos]["film.mp4"] = new("film", Noon, 5L << 30);
        _format = "FAT32";
        _folders.ReadOnly.Add(chosen.Path);

        Assert.Equal("film.mp4", _setup.TooLargeFor(task, chosen, CancellationToken.None)?.Path);
        Assert.Equal(PlaceRefusal.FileTooLarge, _setup.Add(task, chosen)?.Reason);
        _format = null;
        Assert.Equal(PlaceRefusal.CannotWrite, _setup.Add(task, chosen)?.Reason);

        Assert.Single(task.Task.Links);
        Assert.False(_folders.Look(chosen.Path).CanBeRead);
        Assert.Empty(_store.GetDrives());
    }

    private StoredTask Started()
    {
        var start = _setup.Start(Draft(TaskPurpose.Backup, new ChosenFolder(Nas)));
        _scheduler = new Scheduler(_store, _places, _work, new FakePower(), _time);
        return new StoredTask(_store, _places, _work, new FileMover().SetAside, _engine, _time, _scheduler, start.Task!.Id);
    }

    /// <summary>R-UI-001.TC-2 (C6): a start that comes to nothing leaves nothing, neither a marker nor a folder.</summary>
    [Fact]
    public void AStartThatFailsLeavesNothing()
    {
        _folders.ReadOnly.Add(Nas);
        var started = _setup.Start(Draft(TaskPurpose.Backup, new ChosenFolder(@"E:\Photos", true), new ChosenFolder(Nas)));

        Assert.Equal((PlaceRefusal.CannotWrite, Nas), (started.Refusal?.Reason, started.Folder));
        AssertNothingWritten();
        Assert.False(_folders.Look(@"E:\Photos").CanBeRead);
    }

    /// <summary>What another task has marked is not this one's to remove.</summary>
    [Fact]
    public void AFailedStartKeepsWhatWasThereBefore()
    {
        Assert.NotNull(_setup.Start(Draft(TaskPurpose.Backup, new ChosenFolder(Nas))).Task);
        var (markers, places) = (_folders.Markers.ToList(), _store.GetPlaces().Count);
        _ = _folders[@"D:\Other"];
        _folders.ReadOnly.Add(@"D:\Other");

        Assert.Equal(PlaceRefusal.CannotWrite, _setup.Start(Draft(TaskPurpose.Backup, new ChosenFolder(@"D:\Other"))).Refusal?.Reason);

        Assert.Equal(markers, _folders.Markers);
        Assert.Equal(places, _store.GetPlaces().Count);
        Assert.Single(_store.GetTasks());
    }

    /// <summary>One folder with two addresses is only told by its marker, which it gets with the start (R-SAF-003.C1).</summary>
    [Fact]
    public void TheSameFolderWithAnotherAddressIsFoundAtTheStart()
    {
        // The markers are shared, as those of one folder are.
        var twin = new TwinPlaces(_folders, Photos, @"\\laptop\users\photos");
        var drives = new DriveRegistry(_store, _partitions, twin, _folders, _time);
        var places = new PlaceRegistry(_store, twin, _folders, _letters, drives, _time);
        var setup = new TaskSetup(
            _store, places, drives, _work, _folders, _engine, _time);
        var draft = Draft(TaskPurpose.Same, new ChosenFolder(@"\\laptop\users\photos"));

        Assert.Null(setup.Check(draft, draft.Destinations[0]));
        Assert.Equal(PlaceRefusal.AlreadyUsed, setup.Start(draft).Refusal?.Reason);
        AssertNothingWritten();
    }

    /// <summary>R-UI-001.TC-2 (C7): a typed address is taken, and its computer is offered by name to the next task.</summary>
    [Fact]
    public void ANetworkComputerIsOfferedOnceItWasUsed()
    {
        Assert.Equal(["Elements"], _setup.Offers().Select(o => o.Name));
        Assert.NotNull(_setup.Start(Draft(TaskPurpose.Same, new ChosenFolder(Nas))).Task);
        Assert.Equal([new PlaceOffer("NAS", @"\\nas\documents"), new PlaceOffer("Elements", Drive)], _setup.Offers());
    }

    [Theory]
    [InlineData(@"\\nas\nothing", false, PlaceRefusal.CannotOpen, null)]
    [InlineData(@"E:\", false, PlaceRefusal.WholeDrive, @"E:\Photos")]
    [InlineData(@"\\nas\documents", false, PlaceRefusal.WholeDrive, @"\\nas\documents\Photos")]
    [InlineData(@"C:\Photos\Backup", true, PlaceRefusal.Overlaps, null)]
    [InlineData(@"E:\Photos", true, null, null)]
    [InlineData(@"X:\Photos", true, PlaceRefusal.CannotOpen, null)]
    public void AFolderThatCannotWorkIsRefused(string folder, bool isNew, PlaceRefusal? reason, string? suggestion)
    {
        var draft = Draft(TaskPurpose.Backup, new ChosenFolder(folder, isNew));
        var refusal = _setup.Check(draft, draft.Destinations[0]);
        Assert.Equal((reason, suggestion), (refusal?.Reason, refusal?.Suggestion));
    }

    [Fact]
    public void TwoDestinationsCannotBeTheSameFolder()
    {
        var draft = Draft(TaskPurpose.Backup, new ChosenFolder(@"E:\Photos", true), new ChosenFolder(@"E:\Photos\More", true));
        Assert.NotNull(_setup.Check(draft, draft.Destinations[1]));

        draft = Draft(TaskPurpose.Backup, new ChosenFolder(@"E:\Photos", true), new ChosenFolder(@"E:\Photos", true));
        Assert.Equal(PlaceRefusal.AlreadyUsed, _setup.Check(draft, draft.Destinations[1])?.Reason);
    }

    private static TaskDraft Draft(TaskPurpose purpose, params IReadOnlyList<ChosenFolder> destinations) =>
        new("Photos", purpose, new ChosenFolder(Photos), destinations);

    private void AssertNothingWritten()
    {
        Assert.Empty(_folders.Markers);
        Assert.Empty(_store.GetPlaces());
        Assert.Empty(_store.GetTasks());
    }

    /// <summary>One folder that has two addresses.</summary>
    private sealed class TwinPlaces(MemoryPlaces places, string folder, string address) : IPlaceFolders
    {
        public FolderLook Look(string path) => places.Look(path == address ? folder : path);

        public DriveMarkerLook LookAtDrive(string root) => places.LookAtDrive(root);
    }
}
