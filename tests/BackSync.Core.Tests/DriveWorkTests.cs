namespace BackSync.Core.Tests;

/// <summary>R-PLC-004.TC-1: letting go of a drive, with a made-up Windows and clock.</summary>
public sealed class DriveWorkTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly Partition Usb = new(@"E:\", "BACKUP_A", "5A2C-91F4", "WD-1", "My Passport", "exFAT", 2_000);
    private static readonly Partition Second = new(@"F:\", "MORE", "77AA-0001", "WD-1", "My Passport", "exFAT", 1_000);

    private readonly FakeTime _time = new(Noon);
    private readonly MemoryPlaces _files = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakeNotices _notices = new();
    private readonly FakeNetwork _network = new();
    private readonly FakeFolders _folders;
    private readonly List<string> _calls = [];
    private readonly FakeRemoval _removal;
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;
    private readonly PlaceWatcher _watcher;
    private readonly DriveWork _work;
    private readonly Guid _place;
    private readonly Guid _drive;

    public DriveWorkTests()
    {
        _folders = new FakeFolders(_files);
        _removal = new FakeRemoval(_calls);
        _drives = new DriveRegistry(_store, _partitions, _folders, _files, _time);
        _places = new PlaceRegistry(_store, _folders, _files, _network, _drives, _time);
        _watcher = new PlaceWatcher(_store, _places, _drives, _partitions, _notices, _network, _time);
        _work = new DriveWork(_drives, _removal, _time);
        _partitions.Connected.Add(Usb);
        _ = _files[@"E:\Photos"];
        _place = _places.Choose(@"E:\Photos", TaskPurpose.Backup, PlaceSide.Destination).Place!.Id;
        _drive = _store.GetDrives()[0].Id;
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _folders.Dispose();
        _store.Dispose();
    }

    private bool CanStart(string folder = @"E:\Photos")
    {
        using var job = _work.Begin(@"C:\Mine", folder);
        return job is not null;
    }

    /// <summary>C1, C2: stop, close the handles, eject, in this order.</summary>
    [Fact]
    public async Task WindowsIsAskedWhenTheRunHasStoppedAndClosedItsHandles()
    {
        var job = _work.Begin(@"C:\Mine", @"E:\Photos")!;
        var run = Task.Run(() =>
        {
            job.NoNewFile.WaitHandle.WaitOne();
            _calls.Add(job.Now.IsCancellationRequested ? "cut off" : "stop");
            job.Dispose();
        });

        var result = _work.Unplug(_drive);
        await run;

        Assert.Equal(UnplugResult.Released, result);
        Assert.Equal([@"watch E:\", "stop", @"close E:\", @"eject E:\"], _calls);
    }

    /// <summary>C1: the current file has 10 seconds, and is then discarded.</summary>
    [Fact]
    public async Task TheCurrentFileIsDiscardedAfter10Seconds()
    {
        var job = _work.Begin(@"E:\Photos")!;
        _time.ForgetTimers();
        var unplugging = Task.Run(() => _work.Unplug(_drive));
        _time.WaitForTimer();

        Assert.True(job.NoNewFile.IsCancellationRequested);
        _time.Advance(TimeSpan.FromSeconds(9.9));
        Assert.False(job.Now.WaitHandle.WaitOne(50));
        _time.Advance(TimeSpan.FromSeconds(0.1));
        Assert.True(job.Now.WaitHandle.WaitOne(TimeSpan.FromSeconds(30)));
        Assert.DoesNotContain(@"eject E:\", _calls);
        job.Dispose();

        Assert.Equal(UnplugResult.Released, await unplugging);
        Assert.Equal(@"eject E:\", _calls[^1]);
    }

    /// <summary>C10: work that does not end keeps the drive open, so Windows is not asked.</summary>
    [Fact]
    public async Task WindowsIsNotAskedWhileWorkGoesOn()
    {
        using var job = _work.Begin(@"E:\Photos")!;
        _time.ForgetTimers();
        var unplugging = Task.Run(() => _work.Unplug(_drive));
        _time.WaitForTimer();
        _time.ForgetTimers();
        _time.Advance(TimeSpan.FromSeconds(10));
        _time.WaitForTimer();

        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(UnplugResult.InUseByBackSync, await unplugging.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.DoesNotContain(@"eject E:\", _calls);
    }

    /// <summary>C1: a run on another drive goes on, and one on another partition of this drive does not.</summary>
    [Fact]
    public async Task OnlyTheRunsOnTheDriveStop()
    {
        _partitions.Connected.Add(Second);
        _partitions.Connected.Add(new Partition(@"G:\", "OTHER", "1111-2222", "SAN-9", null, "exFAT", 500));
        _removal.SameDrive = [@"E:\", @"F:\"];
        using var other = _work.Begin(@"C:\Mine", @"G:\Docs")!;
        var same = _work.Begin(@"F:\Docs")!;
        var run = Task.Run(() =>
        {
            same.NoNewFile.WaitHandle.WaitOne();
            same.Dispose();
        });

        Assert.Equal(UnplugResult.Released, _work.Unplug(_drive));
        await run;

        Assert.False(other.NoNewFile.IsCancellationRequested);
        Assert.Equal([true, false], new[] { CanStart(@"G:\Docs"), CanStart(@"F:\Docs") });
    }

    /// <summary>C3: a drive that Windows does not release stays in use.</summary>
    [Fact]
    public void ARefusedDriveCanBeUsedAgain()
    {
        _removal.Allows = false;

        Assert.Equal(UnplugResult.InUse, _work.Unplug(_drive));

        Assert.Equal(PlaceState.Present, _places.Look(_place).State);
        Assert.Equal(PlaceState.Present, _drives.Last(_drive).State);
        Assert.True(CanStart());
    }

    /// <summary>An error while asking is no release either.</summary>
    [Fact]
    public void ADriveIsUsableAfterAnError()
    {
        _removal.DuringEject = () => throw new IOException();

        Assert.Throws<IOException>(() => _work.Unplug(_drive));

        Assert.True(CanStart());
        Assert.Equal(PlaceState.Present, _places.Look(_place).State);
    }

    /// <summary>C2, C5: while Windows is asked, no run starts and nobody else reads the drive.</summary>
    [Fact]
    public async Task NothingReadsTheDriveWhileWindowsIsAsked()
    {
        Task? look = null;
        var asked = 0;
        _removal.DuringEject = () =>
        {
            asked = _partitions.Asked;
            look = Task.Run(() => _places.Look(_place));
            Assert.False(look.Wait(100));
            Assert.Equal(asked, _partitions.Asked);
        };

        _work.Unplug(_drive);

        await look!.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(PlaceState.Released, _places.Last(_place)!.State);
    }

    /// <summary>C5: no start, and no look at it by the watcher either, until the drive arrives again.</summary>
    [Fact]
    public void AReleasedDriveIsLeftAloneUntilItArrives()
    {
        _watcher.Start();
        _time.Advance(TimeSpan.Zero);
        _work.Unplug(_drive);

        // Windows still lists the letter, and tells that something has changed.
        _notices.GivePartitions();
        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal([@"E:\"], _partitions.LeftAlone);
        Assert.Equal((PlaceState.Released, false), (_places.Last(_place)!.State, CanStart()));

        // It is pulled out. That it can be unplugged stays true.
        _partitions.Connected.Clear();
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal((PlaceState.Released, null), _drives.Last(_drive));

        _partitions.Connected.Add(Usb);
        _notices.GivePartitions();
        _time.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal((PlaceState.Present, true), (_places.Last(_place)!.State, CanStart()));
    }

    /// <summary>C5: pulled out and connected again between two looks: Windows gives the device another name.</summary>
    [Fact]
    public void ADriveThatComesBackAtOnceIsAnArrival()
    {
        _partitions.Devices[@"E:\"] = "HarddiskVolume7";
        _work.Unplug(_drive);
        Assert.False(CanStart());

        _partitions.Devices[@"E:\"] = "HarddiskVolume8";

        Assert.Equal(PlaceState.Present, _places.Look(_place).State);
        Assert.True(CanStart());
    }

    [Fact]
    public void ADriveThatIsAwayCannotBeReleased()
    {
        _partitions.Connected.Clear();

        Assert.Equal(UnplugResult.NotConnected, _work.Unplug(_drive));
        Assert.Empty(_calls);
    }

    /// <summary>C4: "Safely remove" of Windows gives no time for the current file, and nothing touches the drive until it is gone.</summary>
    [Fact]
    public async Task TheAnnouncementOfWindowsEndsTheWorkAtOnce()
    {
        var job = _work.Begin(@"E:\Photos")!;
        var run = Task.Run(() =>
        {
            job.Now.WaitHandle.WaitOne();
            job.Dispose();
        });

        _removal.Announce(@"E:\");

        Assert.Equal([@"watch E:\", @"close E:\"], _calls);
        await run;
        Assert.False(CanStart());
        Assert.Equal(PlaceState.Away, _places.Look(_place).State); // Windows itself says when it can be unplugged
        Assert.Equal([@"E:\"], _partitions.LeftAlone);
    }

    /// <summary>C4: work that does not end holds Windows up for 5 seconds at most.</summary>
    [Fact]
    public async Task TheAnnouncementWaits5SecondsAtMost()
    {
        using var job = _work.Begin(@"E:\Photos");
        _time.ForgetTimers();
        var announcing = Task.Run(() => _removal.Announce(@"E:\"));
        _time.WaitForTimer();

        _time.Advance(TimeSpan.FromSeconds(5));

        await announcing.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void ADriveIsUsedAgainWhenTheRemovalIsCancelled()
    {
        _removal.Announce(@"E:\");
        _removal.Cancel(@"E:\");

        Assert.Equal(PlaceState.Present, _places.Look(_place).State);
        Assert.True(CanStart());
    }

    /// <summary>Another program may refuse the removal, and that news may be lost: the drive is not given up for good.</summary>
    [Fact]
    public void ADriveThatIsStillThereAfterAnAnnouncementIsUsedAgain()
    {
        _watcher.Start();
        _time.Advance(TimeSpan.Zero);
        _removal.Announce(@"E:\");
        _notices.GivePartitions();
        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal(PlaceState.Away, _places.Last(_place)!.State);

        _time.Advance(TimeSpan.FromSeconds(60));

        Assert.Equal((PlaceState.Present, true), (_places.Last(_place)!.State, CanStart()));
    }

    /// <summary>C1 in the engine: the copy under way is finished, and nothing is started after it.</summary>
    [Fact]
    public void TheEngineFinishesTheCurrentFile()
    {
        using var stop = new CancellationTokenSource();
        foreach (var root in new[] { "original", "a" })
        {
            _files[root]["1.txt"] = new("1", Noon.UtcDateTime);
            _files[root]["2.txt"] = new("2", Noon.UtcDateTime);
        }

        _ = (_files["backup"], _files["b"]);
        _files.BeforeCopy = _ => stop.Cancel();
        var engine = new SyncEngine(_files, _files, new FakeRoom());
        var rule = new SetAsideRule(Guid.NewGuid(), "Photos", Noon.UtcDateTime, 30);

        var backup = engine.RunBackup("original", "backup", _store, Guid.NewGuid(), rule, null, null, null, default, stop.Token);
        Assert.Equal((RunOutcome.Stopped, 1), (backup.Outcome, backup.Copied));
        Assert.Single(_files["backup"]);

        using var second = new CancellationTokenSource();
        _files.BeforeCopy = _ => second.Cancel();
        var sync = engine.RunSync("a", "b", _store, Guid.NewGuid(), rule, Matches.New, null, null, default, second.Token);
        Assert.Equal((RunOutcome.Stopped, 1), (sync.Outcome, sync.Copied));
        Assert.Single(_files["b"]);
    }
}
