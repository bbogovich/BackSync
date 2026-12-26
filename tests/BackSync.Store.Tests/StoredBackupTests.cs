using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>The backup of the walking skeleton with the real store, engine and folders.</summary>
public sealed class StoredBackupTests : TempFolder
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
            Assert.Null(backup.Facts(look: false).LastSuccessUtc);
            Assert.Equal(RunOutcome.Complete, backup.Run(null, CancellationToken.None).Outcome);
        }

        using var again = Open();
        var known = Create(again, "/other", "/folders");
        Assert.Equal((Original, Backup), (known.OriginalFolder, known.BackupFolder));
        Assert.NotNull(known.Facts(look: false).LastSuccessUtc);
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

        var result = backup.Run(null, CancellationToken.None);

        Assert.Equal(RunOutcome.NotStarted, result.Outcome);
        Assert.Equal([Path.Combine(Folder, folder)], result.Away);
        Assert.Null(store.GetLastRun(store.GetTasks()[0].Links[0].Id));
        Assert.False(File.Exists(Path.Combine(Backup, "a.txt")));
        Assert.False(Directory.Exists(marker));

        // Nor is the folder marked again after a restart.
        Assert.Equal(RunOutcome.NotStarted, Create(store, Original, Backup).Run(null, CancellationToken.None).Outcome);
        Assert.False(Directory.Exists(marker));
    }

    [Fact]
    public void AMissingFolderIsAwayAndNotMadeAgain()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        Directory.Delete(Backup, true);

        Assert.Equal([Backup], backup.Run(null, CancellationToken.None).Away);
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

        var result = Create(store, Original, Backup).Run(null, CancellationToken.None);

        Assert.Equal(RunOutcome.Complete, result.Outcome);
        Assert.Equal([destination.Id, original.Id], store.GetPlaces().Select(p => p.Id));
        Assert.All(store.GetPlaces(), p => Assert.True(p.HasMarker));
        Assert.Equal(link.Id, store.GetTasks()[0].Links[0].Id);
        Assert.NotNull(store.GetLastRun(link.Id));
    }

    // The folder to be made is blocked by a file, so nothing can be set up; it can once the file is gone.
    [Fact]
    public void FoldersThatCannotBeMadeAreTriedAgainWithTheNextRun()
    {
        using var store = Open();
        File.WriteAllText(Backup, "in the way");
        var backup = Create(store, Original, Backup);

        Assert.Equal([Backup], backup.Run(null, CancellationToken.None).Away);
        Assert.Empty(store.GetTasks());

        File.Delete(Backup);
        Assert.Equal(RunOutcome.Complete, backup.Run(null, CancellationToken.None).Outcome);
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

        Assert.Equal(1, backup.Run(null, CancellationToken.None).Copied);

        var known = Assert.Single(store.GetBaseline(store.GetTasks()[0].Links[0].Id));
        Assert.Equal(("a.txt", false, 1L, 1L), (known.Path, known.IsFolder, known.SizeA, known.SizeB));
        Assert.Equal((time, new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc)), (known.TimeAUtc, known.TimeBUtc));
        Assert.Equal(64, known.Hash!.Length);
        var again = backup.Run(null, CancellationToken.None);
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
            Assert.Equal(RunOutcome.Complete, backup.Run(null, CancellationToken.None).Outcome);
            time.Now += TimeSpan.FromHours(1);
        }

        File.WriteAllText(Path.Combine(Original, "b.txt"), "12345678");
        free = new DriveRoom(5, 0);
        var full = backup.Run(null, CancellationToken.None);

        Assert.Equal((RunOutcome.Failed, 3L), (full.Outcome, full.MissingBytes));
        Assert.Equal(4, Assert.Single(full.Offer).Size);
        Assert.Equal(2, mover.SetAside.List(Backup).Count);

        // All of them together would not be enough, so losing them is not offered.
        free = new DriveRoom(0, 1000);
        Assert.Empty(backup.Run(null, CancellationToken.None).Offer);

        backup.MakeRoom(full.Offer);
        Assert.Equal(5, Assert.Single(mover.SetAside.List(Backup)).Size);
    }

    /// <summary>R-BAK-001.C7: the first run asks, also after a restart; the answer holds until the folders are matched, and once only.</summary>
    [Fact]
    public void TheFirstRunIntoAFolderWithFilesWaitsForAnAnswer()
    {
        using var store = Open();
        _ = Create(store, Original, Backup);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        File.WriteAllText(Path.Combine(Backup, "extra.txt"), "extra");
        var mover = new FileMover();
        var backup = Create(store, Original, Backup, mover: mover);

        var held = backup.Run(null, CancellationToken.None);
        Assert.Equal((RunOutcome.Held, 1), (held.Outcome, held.Held!.Count));
        Assert.Equal(RunOutcome.Held, store.GetLastRun(store.GetTasks()[0].Links[0].Id)!.Outcome);
        Assert.Null(store.GetTasks()[0].Links[0].LastSuccessUtc);
        Assert.False(File.Exists(Path.Combine(Backup, "a.txt")));

        backup = Create(store, Original, Backup, mover: mover);
        held = backup.Run(null, CancellationToken.None);
        Assert.Equal(RunOutcome.Held, held.Outcome);
        backup.Agree(held.Held!);
        Assert.Equal(RunOutcome.Stopped, backup.Run(null, new CancellationToken(true)).Outcome);
        Assert.False(store.GetTasks()[0].Links[0].Matched);

        Assert.Equal((RunOutcome.Complete, 1), (backup.Run(null, CancellationToken.None) is var done ? done.Outcome : default, done.Removed));
        Assert.True(store.GetTasks()[0].Links[0].Matched);
        Assert.Equal("extra.txt", Assert.Single(mover.SetAside.List(Backup)).Path);

        // From now on the backup follows the original without asking.
        File.Delete(Path.Combine(Original, "a.txt"));
        Assert.Equal(1, Create(store, Original, Backup, mover: mover).Run(null, CancellationToken.None).Removed);
        Assert.Equal(2, mover.SetAside.List(Backup).Count);
        Assert.Empty(store.GetBaseline(store.GetTasks()[0].Links[0].Id));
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
            _ = backup.Run(null, CancellationToken.None);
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

        Assert.Equal(RunOutcome.Complete, backup.Run(null, CancellationToken.None).Outcome);
        Assert.False(File.Exists(Path.Combine(Backup, "Thumbs.db")));
        var success = time.GetUtcNow().UtcDateTime;
        Assert.Equal(success, backup.Facts(look: false).LastSuccessUtc);

        time.Now += TimeSpan.FromHours(1);
        var busy = Path.Combine(Original, "busy.txt");
        File.WriteAllText(busy, "busy");
        using (new FileStream(busy, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            Assert.Equal(RunOutcome.CompleteWithSkips, backup.Run(null, CancellationToken.None).Outcome);
        }

        var facts = backup.Facts(look: false);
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
        var watch = new Watch(() => during.Add(backup.Facts(look: true)));

        _ = backup.Run(watch, CancellationToken.None);
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");
        _ = backup.Run(watch, CancellationToken.None);

        Assert.All(during, f => Assert.True(f.IsRunning));
        Assert.Null(during[0].LastRun);
        Assert.Equal(RunOutcome.Complete, during[^1].LastRun!.Outcome);
        var after = backup.Facts(look: true);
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
            () => backup.Run(new Watch(() => throw new InvalidOperationException()), CancellationToken.None));

        var facts = backup.Facts(look: false);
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

        Assert.Empty(backup.Facts(look: false).Away);
        Assert.Equal([Backup], backup.Facts(look: true).Away);
        Assert.Equal([Backup], backup.Facts(look: false).Away);

        Directory.Move(Backup + "2", Backup);
        Assert.Empty(backup.Facts(look: true).Away);

        Directory.Move(Original, Original + "2");
        Assert.Equal(RunOutcome.NotStarted, backup.Run(null, CancellationToken.None).Outcome);
        Assert.Equal([Original], backup.Facts(look: false).Away);
    }

    /// <summary>R-HLT-001.C3: a backup that could not be set up ages as well, from the start of BackSync.</summary>
    [Fact]
    public void ABackupThatCannotBeSetUpAgesToo()
    {
        using var store = Open();
        File.WriteAllText(Backup, "in the way");
        var time = new Clock();
        var backup = Create(store, Original, Backup, time);

        var facts = backup.Facts(look: true);
        backup.Reminded();

        Assert.Equal([Backup], facts.Away);
        Assert.Equal(LinkStatus.NoBackupYet, LinkHealth.StatusOf(facts, time.Now.UtcDateTime));
        Assert.True(LinkHealth.IsLate(facts, time.Now.UtcDateTime.AddDays(31)));
    }

    [Fact]
    public void AReminderIsRemembered()
    {
        using var store = Open();
        var time = new Clock();
        Create(store, Original, Backup, time).Reminded();

        Assert.Equal(time.Now.UtcDateTime, Create(store, Original, Backup, time).Facts(look: false).LastRemindedUtc);
    }

    private IStore Open() => SqliteStore.Open(Path.Combine(Folder, "data"), TimeProvider.System).Store!;

    private static StoredBackup Create(
        IStore store, string original, string backup, TimeProvider? time = null, FileMover? mover = null, IDriveRoom? room = null)
    {
        time ??= TimeProvider.System;
        mover ??= new FileMover();
        var places = new PlaceRegistry(store, new PlaceFolders(), mover, new NoLetters(), time);
        return new(
            store, places, mover, mover.SetAside, new SyncEngine(new FolderScanner(), mover, room ?? new Room(() => null)), time,
            "First backup", original, backup);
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

    private sealed class Room(Func<DriveRoom?> room) : IDriveRoom
    {
        public DriveRoom? RoomOn(string folder) => room();
    }

    private sealed class TwoSeconds : DestinationFiles
    {
        public override void SetModified(string path, DateTime modifiedUtc) =>
            base.SetModified(path, new(modifiedUtc.Ticks - (modifiedUtc.Ticks % TimeSpan.FromSeconds(2).Ticks), DateTimeKind.Utc));
    }

    private sealed class NoLetters : IDriveLetters
    {
        public bool IsNetwork(string letter) => false;

        public string? NetworkAddress(string letter) => null;
    }
}
