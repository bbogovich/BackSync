using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Store.Tests;

public sealed partial class StoredTaskTests
{
    /// <summary>
    /// R-SCN-002: a run watches the original before it reads it (C6), and when it has ended a noticed change asks for
    /// the next one (C2).
    /// </summary>
    [Fact]
    public void ARunTellsTheFinderWhenItBeginsAndEnds()
    {
        using var store = Open();
        var time = new FakeTime(DateTimeOffset.UtcNow);
        var notices = new FakeFolderNotices();
        ChangeFinder? finder = null;
        var due = new List<Guid>();
        var late = Path.Combine(Original, "late.txt");
        notices.Starting = _ => File.WriteAllText(late, "late"); // the scan that follows must see it
        var backup = CreateWithWork(store, Original, Backup, time, finder: (places, work, engine) =>
        {
            finder = new ChangeFinder(store, places, work, new FolderScanner(), notices, time);
            finder.Due += due.Add;
            return finder;
        }).Backup;
        using var ending = finder!;
        var link = store.GetTasks()[0].Links[0].Id;
        backup.Facts(look: true); // finds the places
        finder!.Start();
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal([link], due);

        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal([Original], notices.Watched);
        Assert.True(File.Exists(Path.Combine(Backup, "late.txt")));

        File.WriteAllText(late, "later than that");
        notices.Change(Original, "late.txt");
        for (var second = 0; second < 6; second++)
        {
            time.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal([link, link], due);
    }
}
