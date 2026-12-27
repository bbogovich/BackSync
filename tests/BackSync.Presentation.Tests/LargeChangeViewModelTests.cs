using BackSync.Core;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-SAFE-02 and R-SAF-002.C5: what is asked about a large change.</summary>
public class LargeChangeViewModelTests
{
    private static LargeChangeViewModel Ask(LargeChange change) =>
        new(new CardSetup("Photos", TaskPurpose.Backup, 30), "C:/Family photos", "E:/Backup", change, () => Task.CompletedTask, () => Task.CompletedTask);

    /// <summary>TC-3, as in the mockup.</summary>
    [Fact]
    public void ItNamesTheNumbersTheFoldersAndTheSide()
    {
        var asked = Ask(Large.Change(gone: 340, known: 500));

        Assert.Equal("Did you mean to remove 340 files?", asked.Title);
        Assert.Equal("340 of 500 files are gone from “C:/Family photos”.", asked.What);
        Assert.Contains("“E:/Backup” still has them. BackSync has not changed it.", asked.Explanation, StringComparison.Ordinal);
        Assert.Equal([("2024", 212), ("2025", 120), ("Scans", 8)], asked.Folders.Select(f => (f.Folder, f.Files)));
        Assert.Equal("Files gone", asked.FilesHeader);
        Assert.Equal("Remove 340 files from the backup", asked.ProceedText);
        Assert.Null(asked.ShowAllText);
    }

    /// <summary>UXR-GEN-005.C2: the user can tell where removed files can be found, and for how long.</summary>
    [Fact]
    public void ItSaysWhereRemovedFilesAreKept() =>
        Assert.Contains(@"30 days in the hidden folder “.backsync\removed” of the backup", Ask(Large.Change(gone: 340, known: 500)).Explanation, StringComparison.Ordinal);

    /// <summary>S1.</summary>
    [Fact]
    public void ManyChangedFilesAreWarnedOf()
    {
        var asked = Ask(Large.Change(gone: 0, known: 500, changed: 340));

        Assert.Equal("Did you mean to change 340 files?", asked.Title);
        Assert.Equal("340 of 500 files were changed in “C:/Family photos”.", asked.What);
        Assert.Contains("If you did not do this, do not go ahead", asked.Explanation, StringComparison.Ordinal);
        Assert.Equal("Files changed", asked.FilesHeader);
        Assert.Equal("Replace 340 files in the backup", asked.ProceedText);
    }

    [Fact]
    public void RemovedAndChangedFilesAreBothNamed()
    {
        var asked = Ask(Large.Change(gone: 300, known: 500, changed: 40));

        Assert.Equal("Did you mean to remove or change 340 files?", asked.Title);
        Assert.Equal("300 of 500 files are gone from “C:/Family photos”, and 40 were changed.", asked.What);
        Assert.Contains("If you did not do this, do not go ahead", asked.Explanation, StringComparison.Ordinal);
        Assert.Equal("Remove 300 and replace 40 files in the backup", asked.ProceedText);
    }

    /// <summary>S2; a folder with one file too.</summary>
    [Theory]
    [InlineData(1, "Did you mean to remove 1 file?", "Remove 1 file from the backup")]
    [InlineData(340, "Did you mean to remove 340 files?", "Remove 340 files from the backup")]
    public void AnEmptyFolderIsNamedAsEmpty(int files, string title, string proceed)
    {
        var asked = Ask(Large.Change(gone: files, known: files) with { IsEmpty = true });

        Assert.Equal((title, proceed), (asked.Title, asked.ProceedText));
        Assert.Equal("“C:/Family photos” is empty. BackSync has stopped to make sure this is intended.", asked.What);
    }

    /// <summary>What an earlier run of the hour has removed is not put back, and it says where it is.</summary>
    [Fact]
    public void FilesRemovedEarlierAreNamed()
    {
        Assert.Contains(
            "19 files had already been removed or replaced there during the last hour",
            Ask(Large.Change(gone: 6, known: 100) with { Earlier = 19 }).Explanation, StringComparison.Ordinal);
        Assert.DoesNotContain("last hour", Ask(Large.Change(gone: 340, known: 500)).Explanation, StringComparison.Ordinal);
    }

    /// <summary>E2: the first folders, and all of them when asked for. Files outside any folder have a name too.</summary>
    [Fact]
    public void AllFoldersAreShownWhenAskedFor()
    {
        var files = Enumerable.Range(0, 12).Select(i => Large.File($"{i:00}/a.jpg")).Append(Large.File("top.jpg")).ToList();
        var asked = Ask(new LargeChange(Side.A, files, [], 20, 0, false));
        var told = 0;
        asked.PropertyChanged += (_, _) => told++;

        Assert.Equal(5, asked.Folders.Count);
        Assert.Equal("Show all 13 folders", asked.ShowAllText);
        asked.ShowAllCommand.Execute(null);

        Assert.Equal(13, asked.Folders.Count);
        Assert.Contains(asked.Folders, f => f.Folder == "Not in a folder");
        Assert.Null(asked.ShowAllText);
        Assert.Equal(1, told);
    }
}

internal static class Large
{
    /// <summary>In the folders of the mockup: 2024 has 212, 2025 has 120, and Scans the rest.</summary>
    public static LargeChange Change(int gone, int known, int changed = 0) => new(
        Side.A,
        [
            .. Enumerable.Range(1, gone + changed).Select(i => File(
                $"{(i <= 212 ? "2024" : i <= 332 ? "2025" : "Scans")}/{i}.jpg", isChanged: i > gone)),
        ],
        [], known, 0, false);

    public static ChangedFile File(string path, bool isChanged = false) => new(
        new FileEntry(path, false, 1, DateTime.UnixEpoch), isChanged ? new FileEntry(path, false, 2, DateTime.UnixEpoch) : null);
}
