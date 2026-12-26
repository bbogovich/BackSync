using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>R-DAT-001.TC-1 for C1 and C3: a damaged database is kept, and an empty one is started.</summary>
public sealed class DamageTests : TempFolder
{
    [Theory]
    [InlineData("garbage")]
    [InlineData("zeros")]
    [InlineData("zeros after the header")]
    [InlineData("cut short")]
    [InlineData("bad pages")]
    public void ADamagedStoreIsKeptAndAnEmptyOneStarted(string damage)
    {
        using (var store = SqliteStore.Open(Folder, TimeProvider.System).Store!)
        {
            var link = Samples.AddTask(store).Links[0].Id;
            store.SaveBaseline(link, Enumerable.Range(0, 2000).Select(i => Samples.Entry($"folder/file {i}")));
        }

        var bytes = File.ReadAllBytes(Database);
        switch (damage)
        {
            case "garbage":
                new Random(1).NextBytes(bytes);
                break;
            case "zeros":
                bytes.AsSpan().Clear();
                break;
            case "zeros after the header":
                bytes.AsSpan(100).Clear();
                break;
            case "cut short":
                bytes = bytes[..(bytes.Length / 2)];
                break;
            default:
                new Random(1).NextBytes(bytes.AsSpan(bytes.Length / 2, 8192));
                break;
        }

        File.WriteAllBytes(Database, bytes);

        var opening = SqliteStore.Open(Folder, TimeProvider.System);

        Assert.Equal(StoreState.StartedAgain, opening.State);
        Assert.Equal(bytes, File.ReadAllBytes(opening.DamagedCopy!));
        Assert.Equal(Folder, Path.GetDirectoryName(opening.DamagedCopy));
        using (var store = opening.Store!)
        {
            Assert.Empty(store.GetTasks());
            Samples.AddTask(store);
        }

        var again = SqliteStore.Open(Folder, TimeProvider.System);
        using var kept = again.Store!;
        Assert.Equal(StoreState.Ready, again.State);
        Assert.Single(kept.GetTasks());
    }
}
