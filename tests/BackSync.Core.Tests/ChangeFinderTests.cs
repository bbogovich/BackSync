namespace BackSync.Core.Tests;

/// <summary>R-SCN-002: changes are found by notices and by full scans, with a made-up clock and made-up notices.</summary>
public sealed class ChangeFinderTests : IDisposable
{
    private const string Mine = @"C:\Mine";
    private const string Copy = @"D:\Copy";
    private const string OnUsb = @"E:\Photos";
    private const string Share = @"\\nas\home";

    private static readonly DateTimeOffset Noon = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly Partition Usb = new(@"E:\", "BACKUP_A", "5A2C-91F4", "WD-1", "My Passport", "exFAT", 2_000);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Mine", Noon.UtcDateTime, 30);

    private readonly FakeTime _time = new(Noon);
    private readonly MemoryPlaces _files = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakeNetwork _network = new();
    private readonly FakeFolders _folders;
    private readonly List<string> _calls = [];
    private readonly FakeRemoval _removal;
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly FakeFolderNotices _notices = new();
    private readonly SyncEngine _engine;
    private readonly ChangeFinder _finder;

    // The links for which a run was asked for, and when.
    private readonly List<(Guid Link, TimeSpan At)> _due = [];

    public ChangeFinderTests()
    {
        _folders = new FakeFolders(_files);
        _removal = new FakeRemoval(_calls);
        _drives = new DriveRegistry(_store, _partitions, _folders, _files, _time);
        _places = new PlaceRegistry(_store, _folders, _files, _network, _drives, _time);
        _work = new DriveWork(_drives, _removal, _time);
        _engine = new SyncEngine(_files, _files, new FakeRoom(), _time);
        _finder = new ChangeFinder(_store, _places, _work, _files, _notices, _time);
        _engine.Scanned += _finder.Scanned;
        _finder.Due += link => _due.Add((link, _time.GetUtcNow() - Noon));
        _finder.Failed += e => throw new InvalidOperationException("The finder failed.", e);
        _partitions.Connected.Add(Usb);
        _network.Answering.Add("nas");
        foreach (var folder in new[] { @"C:\", @"D:\", Mine, Copy, OnUsb, Share })
        {
            _ = _files[folder];
        }
    }

    public void Dispose()
    {
        _finder.Dispose();
        _folders.Dispose();
        _store.Dispose();
    }

    /// <summary>C2: a file that goes on growing is handled once, 5 seconds after its last change.</summary>
    [Fact]
    public void AGrowingFileIsCopiedOnceWhenItRests()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        for (var second = 2; second <= 20; second += 2)
        {
            Advance(2);
            Write(Mine, "film.mp4", new string('x', second));
        }

        Advance(4.9);
        Assert.Empty(_due);
        Advance(0.1);
        Assert.Equal([(link, TimeSpan.FromSeconds(25))], _due);

        Run(link);
        Advance(600);
        Assert.Equal(20, _files[Copy]["film.mp4"]!.Contents.Length);
        Assert.Single(_due);
    }

    /// <summary>C2: a notice alone does not make a file wait longer; only another size or time does.</summary>
    [Fact]
    public void ANoticeWithoutAChangeDoesNotDelay()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        Write(Mine, "a.txt", "a");
        Advance(3);
        _notices.Change(Mine, "a.txt");
        Advance(2);

        Assert.Equal([(link, TimeSpan.FromSeconds(5))], _due);
    }

    /// <summary>C2: a file that never rests does not hold up the others for more than 30 seconds.</summary>
    [Fact]
    public void AFileThatNeverRestsDoesNotHoldUpTheOthers()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        Write(Mine, "a.txt", "a");
        for (var second = 1; second <= 40 && _due.Count == 0; second++)
        {
            Write(Mine, "log.txt", new string('x', second));
            Advance(1);
        }

        Assert.Equal([(link, TimeSpan.FromSeconds(35))], _due);
    }

    /// <summary>R-CHK-002: a checkpoint is saved when the user asks, never because a file has changed: each is a full copy.</summary>
    [Fact]
    public void AChangeStartsNoCheckpoint()
    {
        Add(TaskPurpose.Checkpoint, Mine, Copy);
        _finder.Start();
        Write(Mine, "a.txt", "a");
        Advance(3600);
        Assert.Empty(_due);
        Assert.Empty(_notices.Watched);
    }

    /// <summary>C1: of a backup only the original matters, of two folders kept the same both do.</summary>
    [Fact]
    public void TheFoldersWhoseChangesMatterAreWatched()
    {
        Started(TaskPurpose.Backup, Mine, Copy);
        Assert.Equal([Mine], _notices.Watched);

        var same = Add(TaskPurpose.Same, OnUsb, Share);
        Tick();
        Run(same);
        Assert.Equal([Mine, OnUsb, Share], _notices.Watched);
    }

    /// <summary>C1: only automatic tasks, and not while they are paused.</summary>
    [Fact]
    public void OnlyAutomaticTasksAreLookedAt()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        Change(t => t with { Mode = TaskMode.OnRequest });
        Assert.Empty(_notices.Watched);
        Advance(24 * 3600);
        Assert.Empty(_due);

        Change(t => t with { Mode = TaskMode.Automatic, Paused = true });
        Advance(24 * 3600);
        Assert.Empty(_due);

        Change(t => t with { Paused = false });
        Assert.Equal([link], _due.Select(d => d.Link));
    }

    /// <summary>C3, C6: lost notices lead to a scan, and the watch runs again before that scan reads anything.</summary>
    [Fact]
    public void LostNoticesLeadToAFullScan()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        Advance(3600);
        _notices.Lose(Mine);
        Tick();

        Assert.Empty(_notices.Watched);
        Assert.Equal([link], _due.Select(d => d.Link));
        _finder.Begun(link);
        Assert.Equal([Mine], _notices.Watched);
    }

    /// <summary>C3, C6: what is lost during a run is looked for by another one.</summary>
    [Fact]
    public void NoticesLostDuringARunLeadToAnotherOne()
    {
        var link = Started(TaskPurpose.Same, Mine, Copy);
        Advance(3600);
        _finder.Begun(link);
        _notices.Lose(Copy);
        Tick();
        Assert.Empty(_due);
        _finder.Ended(link, new RunResult(RunOutcome.Complete, 0, 0, []));
        Tick();

        Assert.Equal([link], _due.Select(d => d.Link));
    }

    /// <summary>A watch that is lost again and again does not lead to one scan after the other.</summary>
    [Fact]
    public void AWatchThatKeepsFailingIsGivenTime()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        var starts = new List<TimeSpan>();
        for (var second = 0; second < 1200; second++)
        {
            if (_notices.Watched.Count > 0)
            {
                _notices.Lose(Mine);
            }

            Tick();
            if (_due.Count > 0)
            {
                starts.Add(_due[0].At);
                _due.Clear();
                Run(link);
            }

            Advance(1);
        }

        // After 1, 2, 3, 4 and 5 minutes.
        Assert.InRange(starts.Count, 4, 6);
    }

    /// <summary>C3: each of the events leads to one full scan of each link.</summary>
    [Fact]
    public void EachEventLeadsToOneFullScan()
    {
        // BackSync starts.
        var usb = Add(TaskPurpose.Same, Mine, OnUsb);
        var other = Add(TaskPurpose.Backup, Mine, Copy);
        _finder.Start();
        AssertOneRunOf(usb, other);

        // A task is created.
        var created = Add(TaskPurpose.Backup, Copy, Share);
        _finder.Read();
        AssertOneRunOf(created);

        // A place goes and arrives.
        _partitions.Connected.Clear();
        Look(usb);
        Tick();
        Assert.Empty(_due);
        Assert.Equal([Mine, Copy], _notices.Watched);
        _partitions.Connected.Add(Usb);
        Look(usb);
        AssertOneRunOf(usb);

        // The computer wakes up.
        _finder.AfterSleep();
        AssertOneRunOf(usb, other, created);

        // Notices are lost.
        Advance(60);
        _notices.Lose(OnUsb);
        AssertOneRunOf(usb);
    }

    /// <summary>C3: a place that is away is waited for, also when BackSync starts without it.</summary>
    [Fact]
    public void ALinkWaitsForItsPlace()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        _partitions.Connected.Clear();
        Look(link);
        _finder.Start();
        Advance(24 * 3600);
        Assert.Empty(_due);

        _partitions.Connected.Add(Usb);
        Look(link);
        AssertOneRunOf(link);
    }

    /// <summary>C4, C5: from the start of one full scan to the next.</summary>
    [Theory]
    [InlineData(Share, 30, 15 * 60)]
    [InlineData(Share, 4 * 60, 40 * 60)]
    [InlineData(Copy, 30, 6 * 3600)]
    [InlineData(Copy, 3600, 6 * 3600)]
    public void FullScansAreRepeated(string destination, int scanSeconds, int nextSeconds)
    {
        var link = Add(TaskPurpose.Backup, Mine, destination);
        _finder.Start();
        Tick();
        _due.Clear();
        _finder.Begun(link);
        Advance(scanSeconds);
        _finder.Scanned(link, TimeSpan.FromSeconds(scanSeconds));
        _finder.Ended(link, new RunResult(RunOutcome.Complete, 0, 0, []));

        Advance(nextSeconds - scanSeconds - 1);
        Assert.Empty(_due);
        Advance(1);
        Assert.Equal([(link, TimeSpan.FromSeconds(nextSeconds))], _due);
    }

    /// <summary>V1: without any notice every change still arrives, with the next full scan.</summary>
    [Fact]
    public void WithoutNoticesEveryChangeArrives()
    {
        var link = Started(TaskPurpose.Same, Mine, Copy);
        _files[Mine]["new.txt"] = new("new", Now);
        _files[Copy]["other/deep.txt"] = new("deep", Now);
        _files[Copy]["other"] = null;
        Advance((6 * 3600) - 1);
        Assert.Empty(_due);
        Advance(1);
        AssertOneRunOf(link);

        _files[Mine].Remove("new.txt");
        Advance(6 * 3600);
        AssertOneRunOf(link);
        Assert.Equal(["other", "other/deep.txt"], _files[Mine].Keys);
        Assert.Equal(["other", "other/deep.txt"], _files[Copy].Keys);
    }

    /// <summary>What BackSync writes itself is noticed too, but leads to no run.</summary>
    [Fact]
    public void ItsOwnCopiesLeadToNoRun()
    {
        var link = Started(TaskPurpose.Same, Mine, Copy);
        Write(Mine, "a.txt", "a");
        Advance(5);
        _finder.Begun(link);
        Sync(link);
        foreach (var path in new[] { "a.txt", "a.txt.backsync-part", ".backsync/set-aside/x/a.txt", ".backsync", "~$a.docx" })
        {
            _notices.Give(Copy, new FolderNotice(path, true));
        }

        _finder.Ended(link, new RunResult(RunOutcome.Complete, 1, 0, []));
        _due.Clear();
        Advance(3600);

        Assert.Empty(_due);
        Assert.True(_files[Copy].ContainsKey("a.txt"));
    }

    /// <summary>A file that was made and is gone again leads to no run, and a folder whose time alone changed neither.</summary>
    [Fact]
    public void WhatLeavesNoTraceLeadsToNoRun()
    {
        Started(TaskPurpose.Same, Mine, Copy);
        _files[Mine]["folder"] = null;
        _notices.Change(Mine, "folder");
        _notices.Give(Mine, new FolderNotice("gone.txt", true));
        Advance(3600);

        Assert.Empty(_due);
    }

    /// <summary>A folder that got its name now can hold anything, and nothing more is told about what is in it.</summary>
    [Fact]
    public void AMovedFolderLeadsToARun()
    {
        var link = Started(TaskPurpose.Same, Mine, Copy);
        _files[Mine]["album"] = null;
        _notices.Give(Mine, new FolderNotice("album", true));
        Advance(5);
        AssertOneRunOf(link);

        _notices.Give(Mine, new FolderNotice("album", true));
        Advance(5);
        AssertOneRunOf(link);
    }

    /// <summary>R-SCN-001.C3: the names to leave out can change while folders are watched, and then every folder is read once.</summary>
    [Fact]
    public void WhatIsLeftOutChangesWhileFoldersAreWatched()
    {
        var link = Started(TaskPurpose.Same, Mine, Copy);
        _files.LeaveOut = LeaveOutRules.Standard.With("*.iso");
        _finder.Read();
        AssertOneRunOf(link);

        Write(Mine, "disk.ISO", "film");
        Advance(3600);
        Assert.Empty(_due);

        _finder.Read();
        Tick();
        Assert.Empty(_due); // the same names as before

        _files.LeaveOut = LeaveOutRules.Standard;
        _finder.Read();
        AssertOneRunOf(link);
        Write(Mine, "disk.ISO", "a film");
        Advance(5);
        AssertOneRunOf(link);
    }

    /// <summary>A deletion is a reason to look, like any change.</summary>
    [Fact]
    public void ADeletedFileLeadsToARun()
    {
        _files[Mine]["a.txt"] = new("a", Now);
        _files[Mine]["b.txt"] = new("b", Now);
        var link = Started(TaskPurpose.Same, Mine, Copy);
        _files[Mine].Remove("a.txt");
        _notices.Give(Mine, new FolderNotice("a.txt", true));
        Advance(5);

        AssertOneRunOf(link);
        Assert.Equal(["b.txt"], _files[Copy].Keys);
    }

    /// <summary>R-PLC-004.C1, C9: a watched drive is let go at once when the user asks for it, and stays so.</summary>
    [Fact]
    public void AWatchedDriveCanBeUnplugged()
    {
        var link = Started(TaskPurpose.Same, Mine, OnUsb);
        Assert.Equal([Mine, OnUsb], _notices.Watched);

        Assert.Equal(UnplugResult.Released, _work.Unplug(_store.GetDrives()[0].Id));
        Assert.Equal([Mine], _notices.Watched);
        Assert.Equal([@"close E:\", @"eject E:\"], _calls[^2..]);
        Look(link);
        Advance(24 * 3600);
        Assert.Empty(_due);
        Assert.Equal([Mine], _notices.Watched);
    }

    /// <summary>R-PLC-004.C3: a drive that Windows did not release is watched again, after a full scan.</summary>
    [Fact]
    public void ADriveThatWasNotReleasedIsWatchedAgain()
    {
        var link = Started(TaskPurpose.Same, Mine, OnUsb);
        _removal.Allows = false;
        Assert.Equal(UnplugResult.InUse, _work.Unplug(_store.GetDrives()[0].Id));
        Advance(10);

        AssertOneRunOf(link);
        Assert.Equal([Mine, OnUsb], _notices.Watched);
    }

    /// <summary>R-PLC-004.C4, C6: Windows gets its answer at once, and a removal that is called off is noticed.</summary>
    [Fact]
    public void AWatchedDriveIsLetGoWhenWindowsAnnouncesItsRemoval()
    {
        var link = Started(TaskPurpose.Same, Mine, OnUsb);
        _removal.Announce(@"E:\");
        Assert.Equal([Mine], _notices.Watched);
        Assert.Equal(@"close E:\", _calls[^1]);
        Advance(5);
        Assert.Empty(_due);

        _removal.Cancel(@"E:\");
        Advance(10);
        AssertOneRunOf(link);
        Assert.Equal([Mine, OnUsb], _notices.Watched);
    }

    /// <summary>R-PLC-004.C9: a drive that would keep BackSync's handle without a word from Windows is not watched.</summary>
    [Fact]
    public void ADriveWhoseRemovalIsNotToldIsNotWatched()
    {
        _removal.CanWatch = false;
        var link = Started(TaskPurpose.Same, Mine, OnUsb);
        Assert.Equal([Mine], _notices.Watched);

        Advance(6 * 3600);
        AssertOneRunOf(link);
    }

    /// <summary>A folder that cannot be watched is left to the full scans.</summary>
    [Fact]
    public void AFolderThatCannotBeWatchedIsScanned()
    {
        _notices.Refused.Add(Share);
        var link = Started(TaskPurpose.Same, Mine, Share);
        Assert.Equal([Mine], _notices.Watched);
        _notices.Refused.Clear();
        Advance(15 * 60);

        AssertOneRunOf(link);
        Assert.Equal([Mine, Share], _notices.Watched);
    }

    /// <summary>A run that could not start is asked for again, and one that failed not at once.</summary>
    [Fact]
    public void ARunThatCameToNothingIsAskedForAgain()
    {
        var link = Add(TaskPurpose.Backup, Mine, Copy);
        _finder.Start();
        Tick();
        _due.Clear();
        _finder.Ended(link, new RunResult(RunOutcome.NotStarted, 0, 0, []));
        Advance(10);
        Assert.Single(_due);
        _due.Clear();

        _finder.Begun(link);
        _finder.Ended(link, null);
        Advance(59);
        Assert.Empty(_due);
        Advance(1);
        Assert.Single(_due);
    }

    /// <summary>What the user stops does not start again by itself before the next full scan.</summary>
    [Fact]
    public void AStoppedRunIsLeftAlone()
    {
        var link = Started(TaskPurpose.Backup, Mine, Copy);
        _finder.Begun(link);
        _finder.Ended(link, new RunResult(RunOutcome.Stopped, 0, 0, []));
        Advance((6 * 3600) - 1);
        Assert.Empty(_due);
        Advance(1);
        Assert.Single(_due);
    }

    /// <summary>Notices come on other threads, and never wait while files are looked at or a run begins.</summary>
    [Fact]
    public async Task NoticesDoNotWait()
    {
        var link = Started(TaskPurpose.Same, Mine, Copy);
        _files[Mine]["a.txt"] = new("a", Now);
        using var isStarting = new ManualResetEventSlim();
        using var mayStart = new ManualResetEventSlim();
        _notices.Lose(Copy);
        _notices.Starting = _ =>
        {
            isStarting.Set();
            mayStart.Wait(TimeSpan.FromSeconds(30));
        };
        var run = Task.Run(() => _finder.Begun(link));
        Assert.True(isStarting.Wait(TimeSpan.FromSeconds(30)));

        var telling = Task.Run(() =>
        {
            _notices.Change(Mine, "a.txt");
            _finder.Read();
            Tick();
        });
        try
        {
            await telling.WaitAsync(TimeSpan.FromSeconds(20));
        }
        finally
        {
            mayStart.Set();
        }

        await run;

        _finder.Ended(link, new RunResult(RunOutcome.Complete, 0, 0, []));
        Advance(6);
        Assert.Equal([link], _due.Select(d => d.Link));
    }

    /// <summary>What cannot be read is told and tried again.</summary>
    [Fact]
    public void AnErrorIsToldAndTriedAgain()
    {
        var link = Add(TaskPurpose.Backup, Mine, Copy);
        var errors = new List<Exception>();
        using var finder = new ChangeFinder(_store, _places, _work, _files, _notices, _time);
        var due = 0;
        finder.Failed += errors.Add;
        finder.Due += _ => throw (due++ == 0 ? new IOException() : new InvalidOperationException(link.ToString()));
        finder.Start();
        Tick();
        finder.AfterSleep();
        Tick();

        Assert.IsType<IOException>(Assert.Single(errors));
    }

    /// <summary>Until it is started it watches nothing and asks for nothing, and after its end neither.</summary>
    [Fact]
    public void NothingHappensBeforeTheStartAndAfterTheEnd()
    {
        var link = Add(TaskPurpose.Same, Mine, OnUsb);
        _finder.Read();
        _finder.Begun(link);
        _finder.Ended(link, new RunResult(RunOutcome.Complete, 0, 0, []));
        Advance(24 * 3600);
        Assert.Empty(_due);
        Assert.Empty(_notices.Watched);

        _finder.Start();
        AssertOneRunOf(link);
        _finder.Dispose();
        Assert.Empty(_notices.Watched);
        Advance(24 * 3600);
        Assert.Empty(_due);
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private void Tick() => _time.Advance(TimeSpan.Zero);

    private void Advance(double seconds) => _time.Advance(TimeSpan.FromSeconds(seconds));

    /// <summary>Writes a file as a program does, with the notice of it.</summary>
    private void Write(string folder, string path, string contents)
    {
        _files[folder][path] = new(contents, Now);
        _notices.Change(folder, path);
    }

    private Guid Add(TaskPurpose purpose, string source, string destination)
    {
        var link = new Link(Guid.NewGuid(), Place(destination, PlaceSide.Destination), 7, Now);
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), "Task", purpose, TaskMode.Automatic, null, 30, [], false, Place(source, PlaceSide.Source), [link]));
        return link.Id;

        Guid Place(string folder, PlaceSide side)
        {
            var choice = _places.Choose(folder, purpose, side);
            Assert.Null(choice.Refusal);
            Assert.Equal(folder, _places.Last(choice.Place!.Id)?.Path);
            return choice.Place.Id;
        }
    }

    /// <summary>A link after its first run, with the clock at the start.</summary>
    private Guid Started(TaskPurpose purpose, string source, string destination)
    {
        var link = Add(purpose, source, destination);
        _finder.Start();
        AssertOneRunOf(link);
        return link;
    }

    private void Change(Func<SyncTask, SyncTask> change)
    {
        _store.SaveTask(change(_store.GetTasks().Single()));
        _finder.Read();
        Tick();
    }

    private void Look(Guid link)
    {
        _drives.Look();
        var task = _store.GetTasks().Single(t => t.Links.Any(l => l.Id == link));
        _places.Look(task.SourceId);
        _places.Look(task.Links[0].DestinationId);
    }

    /// <summary>A run was asked for once for each link. It is made, and leads to no other one.</summary>
    private void AssertOneRunOf(params Guid[] links)
    {
        Tick();
        Assert.Equal(links.Order(), _due.Select(d => d.Link).Order());
        _due.Clear();
        foreach (var link in links)
        {
            Run(link);
        }

        Tick();
        Assert.Empty(_due);
    }

    private void Run(Guid link)
    {
        _finder.Begun(link);
        _finder.Ended(link, Sync(link));
    }

    private RunResult Sync(Guid link)
    {
        var task = _store.GetTasks().Single(t => t.Links.Any(l => l.Id == link));
        var (a, b) = (_places.Last(task.SourceId)!.Path!, _places.Last(task.Links[0].DestinationId)!.Path!);
        var result = task.Purpose == TaskPurpose.Same
            ? _engine.RunSync(
                a, b, _store, link, Rule, new SyncMatch(task.Links[0].Matched, "B", null, SetMatched), null, null, CancellationToken.None)
            : _engine.RunBackup(a, b, _store, link, Rule, null, null, null, CancellationToken.None);
        Assert.Equal(RunOutcome.Complete, result.Outcome);
        return result;

        void SetMatched(bool isMatched) =>
            _store.SaveTask(task with { Links = [task.Links[0] with { Matched = isMatched }] });
    }
}
