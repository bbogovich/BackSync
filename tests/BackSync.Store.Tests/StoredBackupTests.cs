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
        Directory.CreateDirectory(Original);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        using (var store = Open())
        {
            var backup = Create(store, Original, Backup);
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

    [Fact]
    public void ARunThatFailsIsRememberedButIsNoSuccess()
    {
        using var store = Open();

        Assert.Equal(RunOutcome.Failed, Create(store, Original, Backup).Run(null, CancellationToken.None).Outcome);

        var link = store.GetTasks()[0].Links[0];
        Assert.Null(link.LastSuccessUtc);
        Assert.Equal(RunOutcome.Failed, store.GetLastRun(link.Id)!.Outcome);
    }

    private IStore Open() => SqliteStore.Open(Path.Combine(Folder, "data"), TimeProvider.System).Store!;

    private static StoredBackup Create(IStore store, string original, string backup) =>
        new(store, new SyncEngine(new FolderScanner(), new FileMover()), TimeProvider.System, "First backup", original, backup);
}
