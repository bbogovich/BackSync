namespace BackSync.Store.Tests;

public sealed class LogFileTests : TempFolder
{
    private string Log => Path.Combine(Folder, "logs", "backsync.log");

    [Fact]
    public void ItAddsLinesInTheFolderOfTheStore()
    {
        var log = new LogFile(Folder, TimeProvider.System);
        log.Write("one");
        log.Write("two");
        Assert.Equal(["one", "two"], File.ReadAllLines(Log).Select(l => l[^3..]));
    }

    [Fact]
    public void AFullFileBecomesTheOldOne()
    {
        var log = new LogFile(Folder, TimeProvider.System);
        log.Write(new string('x', 1024 * 1024));
        log.Write("after");
        Assert.Single(File.ReadAllLines(Log));
        Assert.True(File.Exists(Log + ".old"));
    }

    [Fact]
    public void ItNeverFails()
    {
        File.WriteAllText(Path.Combine(Folder, "logs"), "in the way");
        new LogFile(Folder, TimeProvider.System).Write("lost");
    }
}
