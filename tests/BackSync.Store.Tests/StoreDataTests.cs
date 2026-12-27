namespace BackSync.Store.Tests;

/// <summary>R-RUN-004.TC-3: what a removal deletes when the user has asked for it.</summary>
public sealed class StoreDataTests : TempFolder
{
    [Fact]
    public void EverythingThatBackSyncWroteIsDeletedWithItsFolder()
    {
        var data = Data();

        StoreData.Delete(data);

        Assert.False(Directory.Exists(data));
        StoreData.Delete(data); // there is nothing any more, which is no problem
    }

    /// <summary>What BackSync does not know is not its own.</summary>
    [Fact]
    public void AFileOfTheUserStays()
    {
        var data = Data();
        string[] mine = [Path.Combine(data, "letter.txt"), Path.Combine(data, "logs", "mine.log"), Path.Combine(data, "backsync-mine.db")];
        foreach (var file in mine)
        {
            File.WriteAllText(file, "mine");
        }

        StoreData.Delete(data);

        Assert.Equal(mine.Order(StringComparer.Ordinal), Directory.GetFiles(data, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal));
    }

    /// <summary>A database that cannot be deleted is told, and not taken for deleted.</summary>
    [Fact]
    public void WhatCannotBeDeletedIsSaid()
    {
        var data = Path.Combine(Folder, "BackSync");
        Directory.CreateDirectory(Path.Combine(data, "backsync.db")); // a folder is in its place

        Assert.ThrowsAny<Exception>(() => StoreData.Delete(data));
    }

    private string Data()
    {
        var data = Path.Combine(Folder, "BackSync");
        SqliteStore.Open(data, TimeProvider.System).Store!.Dispose();
        new LogFile(data, TimeProvider.System).Write("a note");
        var opened = Directory.CreateDirectory(Path.Combine(data, "Opened", "0123")).FullName;
        string[] more = ["backsync.db-wal", "backsync.db-shm", "backsync-damaged-20260102-030405.db", "backsync-damaged-20260102-030405.db-wal", "logs/backsync.log.old"];
        foreach (var file in more)
        {
            File.WriteAllText(Path.Combine(data, file), "");
        }

        File.WriteAllText(Path.Combine(opened, "old letter.txt"), "");
        File.SetAttributes(Path.Combine(opened, "old letter.txt"), FileAttributes.ReadOnly);
        return data;
    }
}
