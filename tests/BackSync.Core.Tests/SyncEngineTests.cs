namespace BackSync.Core.Tests;

public class SyncEngineTests
{
    private const string Original = "nas:";
    private const string Backup = "drive:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Photos", Noon, 30);

    private readonly MemoryPlaces _places = new();

    public SyncEngineTests() => _ = _places[Backup];

    private RunResult Run(CancellationToken cancellationToken = default) =>
        new SyncEngine(_places, _places, new FakeRoom()).RunBackup(Original, Backup, Rule, null, null, cancellationToken);

    /// <summary>R-BAK-001.TC-2: 1,000 random runs only read the original.</summary>
    [Fact]
    public void RandomRunsNeverWriteToTheOriginal()
    {
        var random = new Random(2);
        string[] folders = ["", "a/", "a/b/", "c/"];
        _places[Original]["a"] = _places[Original]["a/b"] = _places[Original]["c"] = null;

        for (var run = 0; run < 1000; run++)
        {
            for (var change = 0; change < 4; change++)
            {
                var place = random.Next(4) == 0 ? _places[Backup] : _places[Original];
                var path = folders[random.Next(folders.Length)] + "f" + random.Next(12);
                if (random.Next(4) == 0)
                {
                    place.Remove(path);
                }
                else
                {
                    place[path] = new(new string((char)('a' + random.Next(26)), random.Next(1, 9)), Noon.AddMinutes(random.Next(100_000)));
                }
            }

            var before = _places.Describe(Original);
            var result = Run();

            Assert.Equal(RunOutcome.Complete, result.Outcome);
            Assert.Equal(before, _places.Describe(Original));
            Assert.All(_places[Original], o => Assert.Equal(o.Value, _places[Backup][o.Key]));
            Assert.Equal(0, Run().Copied + Run().Replaced);
        }

        Assert.NotEmpty(_places.WrittenRoots);
        Assert.DoesNotContain(Original, _places.WrittenRoots);
    }

    /// <summary>R-BAK-001.TC-3, second part: a fake NAS to a fake drive writes nowhere else.</summary>
    [Fact]
    public void NasToDriveWritesOnlyToTheDrive()
    {
        _places[Original]["photos"] = null;
        _places[Original]["photos/a.jpg"] = new("picture", Noon);

        Assert.Equal(1, Run().Copied);
        Assert.All(_places.WrittenRoots, root => Assert.Equal(Backup, root));
        Assert.Equal(_places.Describe(Original), _places.Describe(Backup));
    }

    [Fact]
    public void AMissingOriginalFailsAndWritesNothing()
    {
        Assert.Equal(RunOutcome.Failed, Run().Outcome);
        Assert.Empty(_places.WrittenRoots);
    }

    /// <summary>R-PLC-001.C4: a backup that is missing is away; it is not made anew.</summary>
    [Fact]
    public void AMissingBackupFailsAndIsNotMade()
    {
        _places[Original]["a"] = new("x", Noon);
        _places.Remove(Backup);

        Assert.Equal(RunOutcome.Failed, Run().Outcome);
        Assert.Empty(_places.WrittenRoots);
    }

    [Fact]
    public void OneFailureDoesNotStopTheOthers()
    {
        _places[Original]["a"] = _places[Original]["b"] = _places[Original]["c"] = new("x", Noon);
        _places.BeforeCopy = path =>
        {
            if (path == "b")
            {
                throw new IOException("refused");
            }
        };

        var result = Run();

        Assert.Equal(RunOutcome.CompleteWithSkips, result.Outcome);
        Assert.Equal(2, result.Copied);
        Assert.Equal(new SkippedPath("b", SkipReason.CopyFailed), Assert.Single(result.Skipped));
    }

    [Fact]
    public void StoppingEndsBetweenFiles()
    {
        using var stop = new CancellationTokenSource();
        _places[Original]["a"] = _places[Original]["b"] = _places[Original]["c"] = new("x", Noon);
        _places.BeforeCopy = path =>
        {
            if (path == "b")
            {
                stop.Cancel();
            }
        };

        var result = Run(stop.Token);

        Assert.Equal(RunOutcome.Stopped, result.Outcome);
        Assert.Equal(["a"], _places[Backup].Keys);
    }

    [Fact]
    public void ProgressCountsFiles()
    {
        _places[Original]["d"] = null;
        _places[Original]["d/a"] = _places[Original]["d/b"] = new("x", Noon);
        var seen = new Recorder();

        new SyncEngine(_places, _places, new FakeRoom()).RunBackup(Original, Backup, Rule, null, seen, default);

        Assert.Equal([new(0, 2), new(1, 2), new(2, 2)], seen.Values);
    }

    [Fact]
    public void TheEngineReferencesNoWindowsOrInterfaceAssembly()
    {
        string[] forbidden = ["PresentationCore", "PresentationFramework", "WindowsBase", "System.Windows.Forms", "BackSync.Windows"];

        Assert.DoesNotContain(typeof(SyncEngine).Assembly.GetReferencedAssemblies(), a => forbidden.Contains(a.Name));
    }

    private sealed class Recorder : IProgress<RunProgress>
    {
        public List<RunProgress> Values { get; } = [];

        public void Report(RunProgress value) => Values.Add(value);
    }
}
