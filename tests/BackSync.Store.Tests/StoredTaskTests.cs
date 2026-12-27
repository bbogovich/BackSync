using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Store.Tests;

/// <summary>A task with the real store, engine and folders.</summary>
public sealed partial class StoredTaskTests : TempFolder
{
    private string Original => Path.Combine(Folder, "Original");

    private string Backup => Path.Combine(Folder, "Backup");

    [Fact]
    public void ItsResultIsRememberedAfterARestart()
    {
        using (var store = Open())
        {
            var backup = Create(store, Original, Backup);
            File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
            Assert.Null(backup.FactsOne(look: false).LastSuccessUtc);
            Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        }

        using var again = Open();
        var known = Create(again, "/other", "/folders");
        Assert.Equal((Original, Backup), (known.OriginalFolder, Assert.Single(known.Facts(look: false)).Folder));
        Assert.NotNull(known.FactsOne(look: false).LastSuccessUtc);
        var link = Assert.Single(again.GetTasks()).Links[0].Id;
        Assert.Equal((RunOutcome.Complete, 1), (again.GetLastRun(link)!.Outcome, again.GetLastRun(link)!.Copied));
    }

    /// <summary>R-PLC-001.V1: without its marker a place is away, and no run starts.</summary>
    [Theory]
    [InlineData("Original")]
    [InlineData("Backup")]
    public void WithoutAMarkerNoRunStarts(string folder)
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        var marker = Path.Combine(Folder, folder, ".backsync");
        Directory.Delete(marker, true);

        var result = backup.RunOne(null, CancellationToken.None);

        Assert.Equal(RunOutcome.NotStarted, result.Outcome);
        Assert.Equal([Path.Combine(Folder, folder)], result.Away.Select(a => a.Folder));
        Assert.Null(store.GetLastRun(store.GetTasks()[0].Links[0].Id));
        Assert.False(File.Exists(Path.Combine(Backup, "a.txt")));
        Assert.False(Directory.Exists(marker));

        // Nor is the folder marked again after a restart.
        Assert.Equal(RunOutcome.NotStarted, Create(store, Original, Backup).RunOne(null, CancellationToken.None).Outcome);
        Assert.False(Directory.Exists(marker));
    }

    [Fact]
    public void AMissingFolderIsAwayAndNotMadeAgain()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        Directory.Delete(Backup, true);

        Assert.Equal([Backup], backup.RunOne(null, CancellationToken.None).Away.Select(a => a.Folder));
        Assert.False(Directory.Exists(Backup));
    }

    /// <summary>R-PLC-001.C2: what BackSync remembers is lost, and the folders are still recognised.</summary>
    [Fact]
    public void WithANewStoreTheMarkersAreReused()
    {
        IReadOnlyList<Guid> before;
        using (var store = Open())
        {
            _ = Create(store, Original, Backup);
            before = [.. store.GetPlaces().Select(p => p.Id)];
        }

        Directory.Delete(Path.Combine(Folder, "data"), true);
        using var again = Open();
        _ = Create(again, Original, Backup);
        Assert.Equal(before, again.GetPlaces().Select(p => p.Id));
    }

    /// <summary>R-DAT-001.C8: the places of the first layout get their markers, and the task keeps its past.</summary>
    [Fact]
    public void PlacesFromBeforeTheMarkersAreMarked()
    {
        using var store = Open();
        var original = new Place(Guid.NewGuid(), "Original", PlaceKind.Computer, Original, HasMarker: false);
        var destination = new Place(Guid.NewGuid(), "Backup", PlaceKind.Computer, Backup, HasMarker: false);
        var link = new Link(Guid.NewGuid(), destination.Id, 30, DateTime.UtcNow);
        store.SavePlace(original);
        store.SavePlace(destination);
        store.SaveTask(new SyncTask(
            Guid.NewGuid(), "First backup", TaskPurpose.Backup, TaskMode.OnRequest, null, 30, [], false, original.Id, [link]));
        Directory.CreateDirectory(Original);
        Directory.CreateDirectory(Backup);

        var result = Create(store, Original, Backup).RunOne(null, CancellationToken.None);

        Assert.Equal(RunOutcome.Complete, result.Outcome);
        Assert.Equal([destination.Id, original.Id], store.GetPlaces().Select(p => p.Id));
        Assert.All(store.GetPlaces(), p => Assert.True(p.HasMarker));
        Assert.Equal(link.Id, store.GetTasks()[0].Links[0].Id);
        Assert.NotNull(store.GetLastRun(link.Id));
    }

    /// <summary>R-BAK-001.C7: a link that is given another folder has never been matched with it, so its first run asks.</summary>
    [Fact]
    public void AnotherFolderForAKnownLinkIsAskedAbout()
    {
        using var store = Open();
        var original = new Place(Guid.NewGuid(), "Original", PlaceKind.Computer, Original, HasMarker: false);
        var destination = new Place(Guid.NewGuid(), "Backup", PlaceKind.Computer, Backup, HasMarker: false);
        store.SavePlace(original);
        store.SavePlace(destination);
        store.SaveTask(new SyncTask(
            Guid.NewGuid(), "First backup", TaskPurpose.Backup, TaskMode.OnRequest, null, 30, [], false, original.Id,
            [new Link(Guid.NewGuid(), destination.Id, 30, DateTime.UtcNow, Matched: true)]));
        Directory.CreateDirectory(Original);
        Directory.CreateDirectory(Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "new");
        File.WriteAllText(Path.Combine(Backup, "a.txt"), "of another place");
        new FileMover().WriteMarker(Backup, Guid.NewGuid());

        var result = Create(store, Original, Backup).RunOne(null, CancellationToken.None);

        Assert.Equal(RunOutcome.Held, result.Outcome);
        Assert.Equal("of another place", File.ReadAllText(Path.Combine(Backup, "a.txt")));
    }

    /// <summary>R-CPY-001.TC-2 (C3): the drive keeps times to 2 seconds only; the store holds the time it reports.</summary>
    [Fact]
    public void TheTimeTheDriveReportsIsRemembered()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup, mover: new FileMover(new TwoSeconds()));
        var file = Path.Combine(Original, "a.txt");
        File.WriteAllText(file, "a");
        var time = new DateTime(2026, 12, 26, 12, 0, 1, DateTimeKind.Utc).AddMilliseconds(500);
        File.SetLastWriteTimeUtc(file, time);

        Assert.Equal(1, backup.RunOne(null, CancellationToken.None).Copied);

        var known = Assert.Single(store.GetBaseline(store.GetTasks()[0].Links[0].Id));
        Assert.Equal(("a.txt", false, 1L, 1L), (known.Path, known.IsFolder, known.SizeA, known.SizeB));
        Assert.Equal((time, new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc)), (known.TimeAUtc, known.TimeBUtc));
        Assert.Equal(64, known.Hash!.Length);
        var again = backup.RunOne(null, CancellationToken.None);
        Assert.Equal((RunOutcome.Complete, 0, 0), (again.Outcome, again.Copied, again.Replaced));
    }

    /// <summary>R-CPY-002.TC-2 (C5): a full drive loses no set-aside file until the user says so, and then the oldest.</summary>
    [Fact]
    public void AFullDriveOffersTheOldestFilesSetAsideAndDeletesNoneByItself()
    {
        using var store = Open();
        var time = new Clock();
        var mover = new FileMover();
        DriveRoom? free = null;
        var backup = Create(store, Original, Backup, time, mover, new Room(() => free));
        foreach (var contents in (string[])["1111", "22222", "333333"])
        {
            File.WriteAllText(Path.Combine(Original, "a.txt"), contents);
            Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
            time.Now += TimeSpan.FromHours(1);
        }

        File.WriteAllText(Path.Combine(Original, "b.txt"), "12345678");
        free = new DriveRoom(5, 0);
        var full = backup.RunOne(null, CancellationToken.None);

        Assert.Equal((RunOutcome.Failed, 3L), (full.Outcome, full.MissingBytes));
        Assert.Equal(4, Assert.Single(full.Offer).Size);
        Assert.Equal(2, mover.SetAside.List(Backup).Count);

        // All of them together would not be enough, so losing them is not offered.
        free = new DriveRoom(0, 1000);
        Assert.Empty(backup.RunOne(null, CancellationToken.None).Offer);

        backup.MakeRoom(store.GetTasks()[0].Links[0].Id, full.Offer);
        Assert.Equal(5, Assert.Single(mover.SetAside.List(Backup)).Size);
    }

    /// <summary>R-BAK-001.C7: the first run asks, also after a restart; the answer holds until the folders are matched, and once only.</summary>
    [Fact]
    public void TheFirstRunIntoAFolderWithFilesWaitsForAnAnswer()
    {
        using var store = Open();
        _ = Create(store, Original, Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");
        File.WriteAllText(Path.Combine(Backup, "extra.txt"), "extra");
        var mover = new FileMover();
        var backup = Create(store, Original, Backup, mover: mover);

        var held = backup.RunOne(null, CancellationToken.None);
        Assert.Equal((RunOutcome.Held, 1), (held.Outcome, held.Held!.Count));
        Assert.Equal(RunOutcome.Held, store.GetLastRun(store.GetTasks()[0].Links[0].Id)!.Outcome);
        Assert.Null(store.GetTasks()[0].Links[0].LastSuccessUtc);
        Assert.False(File.Exists(Path.Combine(Backup, "a.txt")));

        backup = Create(store, Original, Backup, mover: mover);
        held = backup.RunOne(null, CancellationToken.None);
        Assert.Equal(RunOutcome.Held, held.Outcome);
        backup.Agree(store.GetTasks()[0].Links[0].Id, held.Held!);
        Assert.Equal(RunOutcome.Stopped, backup.RunOne(null, new CancellationToken(true)).Outcome);
        Assert.False(store.GetTasks()[0].Links[0].Matched);

        Assert.Equal((RunOutcome.Complete, 1), (backup.RunOne(null, CancellationToken.None) is var done ? done.Outcome : default, done.Removed));
        Assert.True(store.GetTasks()[0].Links[0].Matched);
        Assert.Equal("extra.txt", Assert.Single(mover.SetAside.List(Backup)).Path);

        // From now on the backup follows the original without asking, unless a change is unusually large.
        File.Delete(Path.Combine(Original, "a.txt"));
        Assert.Equal(1, Create(store, Original, Backup, mover: mover).RunOne(null, CancellationToken.None).Removed);
        Assert.Equal(2, mover.SetAside.List(Backup).Count);
        Assert.Equal("b.txt", Assert.Single(store.GetBaseline(store.GetTasks()[0].Links[0].Id)).Path);
    }

    /// <summary>R-CPY-002.TC-2 (C3): old files go once a day, and only while the place is present.</summary>
    [Fact]
    public void OldFilesAreDeletedOnceADayWhileThePlaceIsPresent()
    {
        using var store = Open();
        var time = new Clock();
        var mover = new FileMover();
        var backup = Create(store, Original, Backup, time, mover);
        foreach (var contents in (string[])["1", "22"])
        {
            File.WriteAllText(Path.Combine(Original, "a.txt"), contents);
            _ = backup.RunOne(null, CancellationToken.None);
        }

        time.Now += TimeSpan.FromDays(30);
        backup.DeleteExpired();
        Assert.Single(mover.SetAside.List(Backup));

        time.Now += TimeSpan.FromHours(23);
        backup.DeleteExpired();
        Assert.Single(mover.SetAside.List(Backup)); // not looked at again within a day

        time.Now += TimeSpan.FromHours(1);
        Directory.Move(Backup, Backup + "2");
        backup.DeleteExpired();
        Assert.Single(mover.SetAside.List(Backup + "2"));

        Directory.Move(Backup + "2", Backup);
        backup.DeleteExpired();
        Assert.Empty(mover.SetAside.List(Backup));
    }

    /// <summary>R-HLT-001.TC-1 (C2, C7): a run with a file in use is no success; one with an ignored Thumbs.db is.</summary>
    [Fact]
    public void AFileInUseIsNoSuccessButAnIgnoredOneIs()
    {
        using var store = Open();
        var time = new Clock();
        var backup = Create(store, Original, Backup, time);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        File.WriteAllText(Path.Combine(Original, "Thumbs.db"), "ignored");

        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.False(File.Exists(Path.Combine(Backup, "Thumbs.db")));
        var success = time.GetUtcNow().UtcDateTime;
        Assert.Equal(success, backup.FactsOne(look: false).LastSuccessUtc);

        time.Now += TimeSpan.FromHours(1);
        var busy = Path.Combine(Original, "busy.txt");
        File.WriteAllText(busy, "busy");
        using (new FileStream(busy, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            Assert.Equal(RunOutcome.CompleteWithSkips, backup.RunOne(null, CancellationToken.None).Outcome);
        }

        var facts = backup.FactsOne(look: false);
        Assert.Equal((success, 1), (facts.LastSuccessUtc, facts.LastRun!.Skipped));
        Assert.Equal(LinkStatus.UpToDateExcept, LinkHealth.StatusOf(facts, time.GetUtcNow().UtcDateTime));
    }

    /// <summary>A-HLT-1.K1: the run that is going on is not taken for one that was stopped.</summary>
    [Fact]
    public void WhileARunIsGoingOnTheOneBeforeCounts()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        var during = new List<LinkFacts>();
        var watch = new Watch(() => during.Add(backup.FactsOne(look: true)));

        _ = backup.RunOne(watch, CancellationToken.None);
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");
        _ = backup.RunOne(watch, CancellationToken.None);

        Assert.All(during, f => Assert.True(f.IsRunning));
        Assert.Null(during[0].LastRun);
        Assert.Equal(RunOutcome.Complete, during[^1].LastRun!.Outcome);
        var after = backup.FactsOne(look: true);
        Assert.Equal((false, RunOutcome.Complete), (after.IsRunning, after.LastRun!.Outcome));
    }

    /// <summary>M-RUN-1.I1: a run that ends with an error reads as stopped, and no run is going on any more.</summary>
    [Fact]
    public void ARunThatEndsWithAnErrorIsAProblem()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");

        Assert.Throws<InvalidOperationException>(
            () => backup.RunOne(new Watch(() => throw new InvalidOperationException()), CancellationToken.None));

        var facts = backup.FactsOne(look: false);
        Assert.Equal((false, RunOutcome.Stopped), (facts.IsRunning, facts.LastRun!.Outcome));
        Assert.Equal(LinkStatus.Problem, LinkHealth.StatusOf(facts, DateTime.UtcNow));
    }

    /// <summary>R-HLT-001.C1: a folder that left is away after the next look, and there again after the one that finds it.</summary>
    [Fact]
    public void AwayIsWhatTheLastLookFound()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        Directory.Move(Backup, Backup + "2");

        Assert.Empty(backup.FactsOne(look: false).Away);
        Assert.Equal([Backup], backup.FactsOne(look: true).Away.Select(a => a.Folder));
        Assert.Equal([Backup], backup.FactsOne(look: false).Away.Select(a => a.Folder));

        Directory.Move(Backup + "2", Backup);
        Assert.Empty(backup.FactsOne(look: true).Away);

        Directory.Move(Original, Original + "2");
        Assert.Equal(RunOutcome.NotStarted, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal([Original], backup.FactsOne(look: false).Away.Select(a => a.Folder));
    }

    /// <summary>R-PLC-003.V1 (C8): the backup folder goes away during a run; nothing is recorded as deleted.</summary>
    [Fact]
    public void ARunThatLosesTheBackupStopsAndForgetsNothing()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        var link = store.GetTasks()[0].Links[0].Id;
        var before = store.GetBaseline(link);

        File.Delete(Path.Combine(Original, "a.txt"));
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");
        var result = backup.RunOne(
            new Watch(() =>
            {
                if (Directory.Exists(Backup))
                {
                    Directory.Move(Backup, Backup + "2");
                }
            }),
            CancellationToken.None);

        Assert.Equal(RunOutcome.Stopped, result.Outcome);
        Assert.Equal([Backup], result.Away.Select(a => a.Folder));
        Assert.Equal(before, store.GetBaseline(link).Where(e => e.Path == "a.txt"));

        Directory.Move(Backup + "2", Backup);
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(["b.txt"], store.GetBaseline(link).Select(e => e.Path));
    }

    /// <summary>R-PLC-003.C8: what the watcher notices stops the run, before the run finds out by itself.</summary>
    [Fact]
    public void ARunStopsWhenItsPlaceIsNoticedToBeAway()
    {
        using var store = Open();
        var (time, mover) = (TimeProvider.System, new FileMover());
        var drives = new DriveRegistry(store, new Partitions(), new PlaceFolders(), mover, time);
        var places = new PlaceRegistry(store, new PlaceFolders(), mover, new NoLetters(), drives, time);
        _ = Create(store, Original, Backup);
        var work = new DriveWork(drives, new Removal(), time);
        using var scheduler = new Scheduler(store, places, work, new FakePower(), time);
        var backup = new StoredTask(
            store, places, work, mover.SetAside, new SyncEngine(new FolderScanner(), mover, new Room(() => null)), time, scheduler,
            store.GetTasks()[0].Id);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        var place = store.GetTasks()[0].Links[0].DestinationId;

        var result = backup.RunOne(
            new Watch(() =>
            {
                if (Directory.Exists(Path.Combine(Backup, ".backsync")))
                {
                    Directory.Delete(Path.Combine(Backup, ".backsync"), true);
                }

                places.Look(place);
            }),
            CancellationToken.None);

        Assert.Equal((RunOutcome.Stopped, Backup), (result.Outcome, Assert.Single(result.Away).Folder));
        Assert.Equal([Backup], backup.FactsOne(look: false).Away.Select(a => a.Folder));
    }

    [Fact]
    public void AReminderIsRemembered()
    {
        using var store = Open();
        var time = new Clock();
        var backup = Create(store, Original, Backup, time);
        backup.Reminded(store.GetTasks()[0].Links[0].Id);

        Assert.Equal(time.Now.UtcDateTime, Create(store, Original, Backup, time).FactsOne(look: false).LastRemindedUtc);
    }

    /// <summary>
    /// R-PLC-002.TC-3 (C8, C9) with a real store and real folders, two of which stand for the roots of drives: no
    /// file is written while the question is open, and the backup goes on after the answer.
    /// </summary>
    [Fact]
    public void ABackupOnADriveWaitsForTheAnswer()
    {
        var (partitions, home) = Drives();
        using var store = Open();
        var backup = Create(store, Original, Path.Combine(home, "Docs"), partitions: partitions);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);

        partitions.Connected[0] = partitions.Connected[0] with { Serial = "P9", HardwareSerial = null };
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");
        var before = Directory.GetFileSystemEntries(home, "*", SearchOption.AllDirectories);
        var result = backup.RunOne(null, CancellationToken.None);

        Assert.Equal(RunOutcome.NotStarted, result.Outcome);
        Assert.Equal(before, Directory.GetFileSystemEntries(home, "*", SearchOption.AllDirectories));

        var drives = new DriveRegistry(store, partitions, new PlaceFolders(), new FileMover(), TimeProvider.System);
        Assert.True(drives.Answer(Assert.Single(drives.Questions()), DriveAnswer.Known, "HOME", false));
        Assert.Equal((RunOutcome.Complete, 1), Outcome(backup.RunOne(null, CancellationToken.None)));
        Assert.Equal(["HOME" + @"\Docs"], Create(store, Original, Backup, partitions: partitions).Facts(look: false).Select(f => f.Folder));
    }

    /// <summary>
    /// UC-2, tutorial 6: the drive that replaces another gets everything, also while BackSync goes on running, and
    /// the old one is not written to any more.
    /// </summary>
    [Fact]
    public void AReplacementGetsACompleteCopy()
    {
        var (partitions, home) = Drives();
        using var store = Open();
        var backup = Create(store, Original, Path.Combine(home, "Docs"), partitions: partitions);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        backup.RunOne(null, CancellationToken.None);
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");

        // The new drive has the hardware number of the old one: a repaired case with another disk in it.
        var place = store.GetPlaces().Single(p => p.Kind == PlaceKind.Drive);
        var bigger = Path.Combine(Folder, "Bigger") + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(bigger);
        var old = partitions.Connected[0];
        partitions.Connected[0] = new Partition(bigger, "BIG", "P5", old.HardwareSerial, null, "exFAT", 8);
        var drives = new DriveRegistry(store, partitions, new PlaceFolders(), new FileMover(), TimeProvider.System);

        Assert.True(drives.Answer(Assert.Single(drives.Questions()), DriveAnswer.Replacement, "Big", true));

        var drive = Assert.Single(store.GetDrives());
        Assert.Equal(("Big", "P5", true), (drive.Name, drive.PartitionSerial, drive.OffSite));
        Assert.NotEqual(place.DriveId, drive.Id);
        Assert.Equal((RunOutcome.Complete, 2), Outcome(backup.RunOne(null, CancellationToken.None)));
        Assert.Equal("a", File.ReadAllText(Path.Combine(bigger, "Docs", "a.txt")));
        Assert.False(File.Exists(Path.Combine(home, "Docs", "b.txt")));

        partitions.Connected.Add(old with { HardwareSerial = "H8" });
        Assert.Empty(drives.Questions());
        Assert.Equal((RunOutcome.Complete, 0), Outcome(backup.RunOne(null, CancellationToken.None)));
    }

    /// <summary>A folder of another place on the new drive keeps its identity.</summary>
    [Fact]
    public void AReplacementDoesNotTakeOverAFolderThatIsAnotherPlace()
    {
        var (partitions, home) = Drives();
        using var store = Open();
        Create(store, Original, Path.Combine(home, "Docs"), partitions: partitions);
        var bigger = Path.Combine(Folder, "Bigger") + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(Path.Combine(bigger, "Docs"));
        var other = Guid.NewGuid();
        new FileMover().WriteMarker(Path.Combine(bigger, "Docs"), other);
        partitions.Connected[0] = partitions.Connected[0] with { Root = bigger, Serial = "P5" };
        var before = store.GetDrives();
        var drives = new DriveRegistry(store, partitions, new PlaceFolders(), new FileMover(), TimeProvider.System);

        Assert.False(drives.Answer(Assert.Single(drives.Questions()), DriveAnswer.Replacement, "Big", false));

        Assert.Equal(other, new PlaceFolders().Look(Path.Combine(bigger, "Docs")).MarkerId);
        Assert.Equal(before, store.GetDrives());
    }

    /// <summary>
    /// R-PLC-004.TC-1 (C1, C2, C5) with real files: the file that is being copied is finished, no other is started,
    /// Windows is asked when the run is over, and nothing runs until the drive has arrived again. Then the rest is done.
    /// </summary>
    [Fact]
    public async Task UnpluggingFinishesTheFileAndTheRestIsDoneWhenTheDriveIsBack()
    {
        var (partitions, home) = Drives();
        var target = Path.Combine(home, "Docs");
        using var store = Open();
        var isRunning = true;
        bool? ranAtEject = null;
        var removal = new Removal { OnEject = () => { ranAtEject = isRunning; return true; } };
        var (backup, work, drives) = CreateWithWork(store, Original, target, partitions: partitions, removal: removal);
        foreach (var name in new[] { "a.txt", "b.txt", "c.txt" })
        {
            File.WriteAllText(Path.Combine(Original, name), name);
        }

        Task<UnplugResult>? unplugging = null;
        var result = backup.RunOne(
            new Watch(() =>
            {
                if (unplugging is null && File.Exists(Path.Combine(target, "a.txt")))
                {
                    unplugging = Task.Run(() => work.Unplug(store.GetDrives()[0].Id));
                    Assert.True(SpinWait.SpinUntil(() => IsRefused(work, target), TimeSpan.FromSeconds(30)));
                }
            }),
            CancellationToken.None);
        isRunning = false;

        Assert.Equal((RunOutcome.Stopped, 1), Outcome(result));
        Assert.Equal(UnplugResult.Released, await unplugging!);
        Assert.NotNull(ranAtEject);
        Assert.Equal(["a.txt"], Directory.GetFiles(target).Select(Path.GetFileName));

        var before = Directory.GetFileSystemEntries(home, "*", SearchOption.AllDirectories);
        result = backup.RunOne(null, CancellationToken.None);
        Assert.Equal((RunOutcome.NotStarted, @"HOME\Docs"), (result.Outcome, Assert.Single(result.Away).Folder));
        Assert.Equal(before, Directory.GetFileSystemEntries(home, "*", SearchOption.AllDirectories));

        var usb = partitions.Connected[0];
        partitions.Connected.Clear();
        Assert.Empty(drives.Questions());
        partitions.Connected.Add(usb);
        Assert.Equal((RunOutcome.Complete, 2), Outcome(backup.RunOne(null, CancellationToken.None)));
    }

    private static bool IsRefused(DriveWork work, string folder)
    {
        using var job = work.Begin(folder);
        return job is null;
    }

    private (Partitions Partitions, string Root) Drives()
    {
        var root = Path.Combine(Folder, "Home") + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(root);
        var partitions = new Partitions();
        partitions.Connected.Add(new Partition(root, "HOME", "P1", "H1", null, "exFAT", 4));
        return (partitions, root);
    }

    private static (RunOutcome, int) Outcome(RunResult result) => (result.Outcome, result.Copied);

    private IStore Open() => SqliteStore.Open(Path.Combine(Folder, "data"), TimeProvider.System).Store!;

    private static StoredTask Create(
        IStore store, string original, string backup, TimeProvider? time = null, FileMover? mover = null, IDriveRoom? room = null,
        IPartitions? partitions = null, IDriveRemoval? removal = null, IScanner? scanner = null,
        TaskPurpose purpose = TaskPurpose.Backup) =>
        CreateWithWork(store, original, backup, time, mover, room, partitions, removal, scanner, purpose).Backup;

    private static (StoredTask Backup, DriveWork Work, DriveRegistry Drives) CreateWithWork(
        IStore store, string original, string backup, TimeProvider? time = null, FileMover? mover = null, IDriveRoom? room = null,
        IPartitions? partitions = null, IDriveRemoval? removal = null, IScanner? scanner = null,
        TaskPurpose purpose = TaskPurpose.Backup, Func<PlaceRegistry, DriveWork, SyncEngine, ChangeFinder>? finder = null)
    {
        time ??= TimeProvider.System;
        mover ??= new FileMover();
        var drives = new DriveRegistry(store, partitions ?? new Partitions(), new PlaceFolders(), mover, time);
        var places = new PlaceRegistry(store, new PlaceFolders(), mover, new NoLetters(), drives, time);
        var work = new DriveWork(drives, removal ?? new Removal(), time);
        var engine = new SyncEngine(scanner ?? new FolderScanner(new FolderLister(), () => store.GetSettings().LeaveOut), mover, room ?? new Room(() => null), time);
        if (store.GetTasks().Count == 0)
        {
            Directory.CreateDirectory(original);
            var draft = new TaskDraft(
                "Docs", purpose, new ChosenFolder(original),
                [new ChosenFolder(backup, IsNew: true, places.NewDriveOf(backup) is { } drive ? new NewDrive(drive.Name, false) : null)]);
            var start = new TaskSetup(store, places, drives, work, mover, engine, time).Start(draft);
            Assert.True(start.Task is not null, $"{start.Refusal}");
        }

        var id = store.GetTasks()[0].Id;
        var scheduler = new Scheduler(store, places, work, new FakePower(), time);
        return (new(store, places, work, mover.SetAside, engine, time, scheduler, id, finder?.Invoke(places, work, engine)), work, drives);
    }

    private sealed class Removal : IDriveRemoval
    {
        public event Action<string>? Announced;

        public event Action<string>? Cancelled
        {
            add { }
            remove { }
        }

        public void Announce(string root) => Announced?.Invoke(root);

        public Func<bool> OnEject { get; set; } = () => true;

        public IReadOnlyList<string> PartitionsWith(string root) => [root];

        public bool Eject(string root) => OnEject();

        public IDisposable? Watch(string root) => null;
    }

    private sealed class Watch(Action act) : IProgress<RunProgress>
    {
        public void Report(RunProgress value) => act();
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Room(Func<string, DriveRoom?> room) : IDriveRoom
    {
        public Room(Func<DriveRoom?> room) : this(_ => room())
        {
        }

        public Func<string, string?> Format { get; init; } = _ => null;

        public DriveRoom? RoomOn(string folder) => room(folder);

        public string? FormatOf(string folder) => Format(folder);
    }

    private sealed class TwoSeconds : DestinationFiles
    {
        public override void SetModified(string path, DateTime modifiedUtc) =>
            base.SetModified(path, new(modifiedUtc.Ticks - (modifiedUtc.Ticks % TimeSpan.FromSeconds(2).Ticks), DateTimeKind.Utc));
    }

    private sealed class Partitions : IPartitions
    {
        public List<Partition> Connected { get; } = [];

        public IReadOnlyList<Partition> GetExternal(IReadOnlyCollection<string> except) =>
            [.. Connected.Where(p => !except.Contains(p.Root))];

        public IReadOnlyList<string> GetMounted() => [.. Connected.Select(p => p.Root)];
    }

    private sealed class NoLetters : IDriveLetters
    {
        public bool IsNetwork(string letter) => false;

        public string? NetworkAddress(string letter) => null;
    }
}

/// <summary>For the tests with one destination.</summary>
internal static class OneDestination
{
    public static RunResult RunOne(this StoredTask backup, IProgress<RunProgress>? progress, CancellationToken cancel)
    {
        var run = Assert.Single(backup.Run(progress, cancel));
        return run.Result ?? throw run.Error!;
    }

    public static LinkFacts FactsOne(this StoredTask backup, bool look) => Assert.Single(backup.Facts(look)).Facts;
}
