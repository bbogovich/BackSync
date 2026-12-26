using System.Diagnostics;
using System.Globalization;
using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>R-DAT-001.TC-1 for C2: the process is ended at 200 random moments while it records entries.</summary>
public sealed class PowerCutTests : TempFolder
{
    private const int Databases = 4;
    private const int CutsEach = 50;

    [Fact]
    public async Task EveryEntryReportedDoneIsThereAfter200Cuts() =>
        await Task.WhenAll(Enumerable.Range(0, Databases).Select(n => Task.Run(() => CutAsync(n))));

    private async Task CutAsync(int number)
    {
        var folder = Path.Combine(Folder, number.ToString(CultureInfo.InvariantCulture));
        var random = new Random(number);
        Guid link;
        using (var store = SqliteStore.Open(folder, TimeProvider.System).Store!)
        {
            link = Samples.AddTask(store).Links[0].Id;
        }

        var next = 0;
        for (var cut = 0; cut < CutsEach; cut++)
        {
            next = await RecordAndCutAsync(folder, link, next, random.Next(0, 60)) + 1;

            var opening = SqliteStore.Open(folder, TimeProvider.System);
            Assert.Equal(StoreState.Ready, opening.State);
            using var store = opening.Store!;
            var sizes = store.GetBaseline(link).Select(e => e.SizeA).Order().ToList();

            // Every reported one; the last may have been written but not yet reported.
            Assert.InRange(sizes.Count, next, next + 1);
            Assert.Equal(Enumerable.Range(0, sizes.Count).Select(i => (long)i), sizes);
            next = sizes.Count;
        }
    }

    /// <summary>Ends the writer some time after its first entry. Returns the last entry it reported done.</summary>
    private static async Task<int> RecordAndCutAsync(string folder, Guid link, int first, int milliseconds)
    {
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, UseShellExecute = false };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "BackSync.Store.Writer.dll"));
        start.ArgumentList.Add(folder);
        start.ArgumentList.Add(link.ToString());
        start.ArgumentList.Add(first.ToString(CultureInfo.InvariantCulture));
        using var writer = Process.Start(start)!;

        var line = await writer.StandardOutput.ReadLineAsync();
        Assert.NotNull(line);
        var rest = writer.StandardOutput.ReadToEndAsync();
        await Task.Delay(milliseconds);
        writer.Kill();
        await writer.WaitForExitAsync();

        // A line that was cut off has no line end and does not count.
        var text = await rest;
        var reported = text[..(text.LastIndexOf('\n') + 1)].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return int.Parse(reported is [.., var last] ? last : line, CultureInfo.InvariantCulture);
    }
}
