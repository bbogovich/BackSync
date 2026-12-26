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
            Assert.Null(backup.LastSuccessUtc);
            Assert.Equal(RunOutcome.Complete, backup.Run(null, CancellationToken.None).Outcome);
        }

        using var again = Open();
        var known = Create(again, "/other", "/folders");
        Assert.Equal((Original, Backup), (known.OriginalFolder, known.BackupFolder));
        Assert.NotNull(known.LastSuccessUtc);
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
        var link = new Link(Guid.NewGuid(), destination.Id, 30);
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

    private IStore Open() => SqliteStore.Open(Path.Combine(Folder, "data"), TimeProvider.System).Store!;

    private static StoredBackup Create(IStore store, string original, string backup)
    {
        var mover = new FileMover();
        var places = new PlaceRegistry(store, new PlaceFolders(), mover, new NoLetters(), TimeProvider.System);
        return new(
            store, places, mover, new SyncEngine(new FolderScanner(), mover), TimeProvider.System, "First backup", original, backup);
    }

    private sealed class NoLetters : IDriveLetters
    {
        public bool IsNetwork(string letter) => false;

        public string? NetworkAddress(string letter) => null;
    }
}
