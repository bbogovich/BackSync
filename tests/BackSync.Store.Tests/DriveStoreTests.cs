using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>Drives in the real store (M-DRV-1).</summary>
public sealed class DriveStoreTests : TempFolder
{
    [Fact]
    public void DrivesAndWhatWasLeftAloneAreRememberedAfterARestart()
    {
        var full = new Drive(Guid.NewGuid(), "Home", "BACKUP", "5A2C-91F4", "WX12", "WD Elements", "exFAT", 4_000_000_000_000, true, @"E:\");
        var bare = new Drive(Guid.NewGuid(), "Other", "", "77B1-0C3E", null, null, "NTFS", 1);
        var place = new Place(Guid.NewGuid(), "Docs", PlaceKind.Drive, @"Backup\Docs", null, true, full.Id);
        var evidence = new DriveEvidence(full.Id, null, "1", null);
        using (var store = Open())
        {
            store.SaveDrive(bare);
            store.SaveDrive(full with { Name = "before" });
            store.SaveDrive(full);
            store.SavePlace(place);
            store.LeaveAlone(evidence);
            store.LeaveAlone(evidence);
            store.LeaveAlone(evidence with { MarkerId = full.Id, HardwareSerial = "h" });
        }

        using var again = Open();
        Assert.Equal([full, bare], again.GetDrives());
        Assert.Equal(place, Assert.Single(again.GetPlaces()));
        Assert.Equal(2, again.GetLeftAlone().Count);
        Assert.Contains(evidence, again.GetLeftAlone());
    }

    /// <summary>Tutorial 6: the drive that takes the place of another gets a complete copy.</summary>
    [Fact]
    public void AReplacementTakesOverThePlacesAndStartsWithoutHistory()
    {
        using var store = Open();
        var old = new Drive(Guid.NewGuid(), "Home", "A", "1", null, null, "exFAT", 1);
        var other = old with { Id = Guid.NewGuid(), Name = "Other" };
        store.SaveDrive(old);
        store.SaveDrive(other);
        var task = Samples.AddTask(store);
        var destination = store.GetPlaces().Single(p => p.Id == task.Links[0].DestinationId) with
        {
            Kind = PlaceKind.Drive, Location = "Backup", DriveId = old.Id,
        };
        store.SavePlace(destination);
        var elsewhere = Samples.AddTask(store);
        foreach (var link in (Link[])[task.Links[0], elsewhere.Links[0]])
        {
            var run = Guid.NewGuid();
            store.StartRun(run, link.Id, Samples.Noon);
            store.FinishRun(run, Samples.Noon, new RunResult(RunOutcome.Complete, 1, 0, []));
            store.SetReminded(link.Id, Samples.Noon);
            store.SaveBaseline(link.Id, [Samples.Entry("a.txt")]);
        }

        store.LeaveAlone(new DriveEvidence(old.Id, null, "9", null));
        var replacement = old with { Id = Guid.NewGuid(), PartitionSerial = "2" };
        var later = Samples.Noon.AddDays(1);

        store.ReplaceDrive(old.Id, replacement, later);

        Assert.Equal(new HashSet<Drive> { replacement, other }, [.. store.GetDrives()]);
        Assert.Equal(destination with { DriveId = replacement.Id }, store.GetPlaces().Single(p => p.Id == destination.Id));
        var links = store.GetTasks().ToDictionary(t => t.Id, t => t.Links[0]);
        Assert.Equal(new Link(task.Links[0].Id, destination.Id, 14, later), links[task.Id]);
        Assert.Empty(store.GetBaseline(task.Links[0].Id));
        Assert.Null(store.GetLastRun(task.Links[0].Id));
        Assert.Empty(store.GetLeftAlone());

        Assert.True(links[elsewhere.Id].Matched);
        Assert.Single(store.GetBaseline(elsewhere.Links[0].Id));
        Assert.NotNull(store.GetLastRun(elsewhere.Links[0].Id));
    }

    /// <summary>An original without a marker would be present on the new drive as soon as any file is there.</summary>
    [Fact]
    public void AnOriginalOnAReplacedDriveIsAwayUntilItIsChosen()
    {
        using var store = Open();
        var old = new Drive(Guid.NewGuid(), "Home", "A", "1", "2", null, "exFAT", 1);
        store.SaveDrive(old);
        store.SavePlace(new Place(Guid.NewGuid(), "Photos", PlaceKind.Drive, "Photos", null, false, old.Id));

        store.ReplaceDrive(old.Id, old with { Id = Guid.NewGuid() }, Samples.Noon);

        Assert.True(Assert.Single(store.GetPlaces()).HasMarker);
    }

    private IStore Open() => SqliteStore.Open(Folder, TimeProvider.System).Store!;
}
