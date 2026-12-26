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

    /// <summary>R-UI-002.C6: enough to find the place in the code, and no name of a file, folder or person.</summary>
    [Fact]
    public void AnErrorIsNotedWithoutItsMessage()
    {
        try
        {
            try
            {
                throw new IOException(@"The file 'C:\Users\Zelda\Budget.xlsx' is in use.");
            }
            catch (IOException e)
            {
                throw new InvalidOperationException("Zelda", e);
            }
        }
        catch (InvalidOperationException e)
        {
            new LogFile(Folder, TimeProvider.System).Write("The backup failed.", e);
        }

        var text = File.ReadAllText(Log);
        Assert.Contains("The backup failed.", text, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException 0x80131509", text, StringComparison.Ordinal);
        Assert.Contains("System.IO.IOException", text, StringComparison.Ordinal);
        Assert.Contains($"{nameof(LogFileTests)}.{nameof(AnErrorIsNotedWithoutItsMessage)}", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Zelda", text.Replace(nameof(AnErrorIsNotedWithoutItsMessage), "", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("Budget", text, StringComparison.Ordinal);
        Assert.DoesNotContain(".cs", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ItNeverFails()
    {
        File.WriteAllText(Path.Combine(Folder, "logs"), "in the way");
        new LogFile(Folder, TimeProvider.System).Write("lost");
    }
}
