namespace BackSync.Core.Tests;

/// <summary>R-CPY-003: names that Windows does not allow, names in two Unicode forms, and files that a drive cannot hold.</summary>
/// <remarks>The places are in memory: the file system of the computer that runs the tests has rules of its own.</remarks>
public sealed class NamesAndSizesTests : IDisposable
{
    private const string A = "nas:";
    private const string B = "drive:";
    private const string OnWindows = "\u00DCbung"; // Übung, with one character for the umlaut
    private const string OnMac = "U\u0308bung"; // the same, with a U and a mark
    private const long FiveGigabytes = 5L << 30;

    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Noon, 30);

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly Guid _link = Guid.NewGuid();
    private string _format = "NTFS";

    public NamesAndSizesTests()
    {
        _ = (_places[A], _places[B]);
        _store.SaveBaseline(_link, [Matches.Root]);
    }

    public void Dispose() => _store.Dispose();

    private static MemoryPlaces.StoredFile File(string contents = "1", int hours = 0, long? size = null) => new(contents, Noon.AddHours(hours), size);

    private RunResult Run(bool isSync) => isSync
        ? Engine().RunSync(A, B, _store, _link, Rule, Matches.Done, null, null, default)
        : Engine().RunBackup(A, B, _store, _link, Rule, null, null, null, default);

    private SyncEngine Engine() => new(_places, _places, new FakeRoom(format: folder => folder == B ? _format : "NTFS"));

    private static (SkipReason, string)[] Skips(RunResult result) => [.. result.Skipped.Select(s => (s.Reason, s.Path))];

    private static int Changes(RunResult result) => result.Copied + result.Replaced + result.Removed;

    [Theory]
    [InlineData("Old: list.txt", NameFault.Character, ":")]
    [InlineData("a<b", NameFault.Character, "<")]
    [InlineData("a>b", NameFault.Character, ">")]
    [InlineData("a\"b", NameFault.Character, "\"")]
    [InlineData("a|b", NameFault.Character, "|")]
    [InlineData("a?b", NameFault.Character, "?")]
    [InlineData("a*b", NameFault.Character, "*")]
    [InlineData("a\\b", NameFault.Character, "\\")]
    [InlineData("folder?/file", NameFault.Character, "?")]
    [InlineData("a\tb", NameFault.Invisible, "\t")]
    [InlineData("con", NameFault.Reserved, "con")]
    [InlineData("NUL.tar.gz", NameFault.Reserved, "NUL")]
    [InlineData("x/Com1.txt", NameFault.Reserved, "Com1")]
    [InlineData("LPT\u00B9", NameFault.Reserved, "LPT\u00B9")]
    [InlineData("etc.", NameFault.Ending, ".")]
    [InlineData("name ", NameFault.Ending, " ")]
    public void ANameThatWindowsDoesNotAllowIsFound(string path, NameFault fault, string detail) =>
        Assert.Equal(new NameProblem(fault, detail), WindowsNames.Find(path));

    [Theory]
    [InlineData(".gitignore")]
    [InlineData("a.b/c d.txt")]
    [InlineData("COM0")]
    [InlineData("COM10.txt")]
    [InlineData("console")]
    [InlineData("my.con")]
    [InlineData("\u00DCbung \u65E5\u672C.txt")]
    public void OtherNamesAreAllowed(string path) => Assert.Null(WindowsNames.Find(path));

    [Theory]
    [InlineData("FAT32", uint.MaxValue)]
    [InlineData("fat", uint.MaxValue)]
    [InlineData("exFAT", long.MaxValue)]
    [InlineData("NTFS", long.MaxValue)]
    [InlineData(null, long.MaxValue)]
    public void OnlyFatHasALimit(string? format, long expected) => Assert.Equal(expected, DriveFormats.LargestFile(format));

    /// <summary>TC-1 (C1): the rest is copied, and no later run takes the file for a deleted one.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFileWithANameThatIsNotAllowedIsSkipped(bool isSync)
    {
        _places[A]["Old: list.txt"] = File();
        _places[A]["New list.txt"] = File();

        for (var run = 0; run < 3; run++)
        {
            var result = Run(isSync);

            Assert.Equal(RunOutcome.CompleteWithSkips, result.Outcome);
            Assert.Equal([(SkipReason.NameNotAllowed, "Old: list.txt")], Skips(result));
            Assert.Equal(run == 0 ? 1 : 0, Changes(result));
        }

        Assert.Equal(["New list.txt"], _places[B].Keys);
        Assert.Equal(2, _places[A].Count);
    }

    /// <summary>C1: a folder that cannot be made is not made under another name, and what is in it stays where it is.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingInAFolderWithANameThatIsNotAllowedIsCopied(bool isSync)
    {
        _places[A]["What?"] = null;
        _places[A]["What?/deep"] = null;
        _places[A]["What?/deep/file"] = File();

        var result = Run(isSync);

        Assert.Equal((SkipReason.NameNotAllowed, "What?"), Skips(result)[0]);
        Assert.All(result.Skipped, s => Assert.Equal(SkipReason.NameNotAllowed, s.Reason));
        Assert.Empty(_places[B]);
        Assert.Equal(3, _places[A].Count);
        Assert.Empty(_places.WrittenRoots);
    }

    /// <summary>C1: such a name keeps the folder that it is in, which was deleted on the other side.</summary>
    [Fact]
    public void AFolderDeletedOnOneSideStaysForAFileThatCannotBeCopied()
    {
        _places[A]["folder"] = null;
        _ = Run(true);
        _places[A]["folder/a:b"] = File();
        _places[B].Remove("folder");

        Assert.Equal([(SkipReason.NameNotAllowed, "folder/a:b")], Skips(Run(true)));
        Assert.Equal(["folder", "folder/a:b"], _places[A].Keys);
    }

    /// <summary>A file in the way of a folder is cleared, whatever is in that folder.</summary>
    [Fact]
    public void ANameThatIsNotAllowedDoesNotKeepWhatIsInTheWayOfItsFolder()
    {
        _places[A]["x"] = null;
        _places[A]["x/a:b"] = File();
        _places[A]["x/ok"] = File();
        _places[B]["x"] = File();

        Assert.Equal([(SkipReason.NameNotAllowed, "x/a:b")], Skips(Run(false)));
        Assert.Equal(["x", "x/ok"], _places[B].Keys);
    }

    /// <summary>What the destination has already is kept up to date and removed like any other file.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANameThatTheDestinationHasIsNoProblem(bool isSync)
    {
        _places[A]["etc."] = _places[B]["etc."] = File();
        _places[A]["other"] = _places[B]["other"] = File(); // an empty side would be held (R-SAF-002.C2)
        _ = Run(isSync);
        _places[A]["etc."] = File("22", 1);
        Assert.Equal((RunOutcome.Complete, 1), (Run(isSync).Outcome, _places.Aside.Count));

        _places[A].Remove("etc.");
        Assert.Equal((RunOutcome.Complete, "other"), (Run(isSync).Outcome, Assert.Single(_places[B]).Key));
    }

    /// <summary>TC-1 (C4, V1): one file, at each run.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheTwoFormsOfANameAreOneFile(bool isSync)
    {
        _places[A][OnMac + ".txt"] = File();
        _places[B][OnWindows + ".txt"] = File();

        for (var run = 0; run < 3; run++)
        {
            var result = Run(isSync);
            Assert.Equal((RunOutcome.Complete, 0), (result.Outcome, Changes(result)));
        }

        Assert.Empty(_places.WrittenRoots);
        Assert.Equal((1, 1), (_places[A].Count, _places[B].Count));
    }

    /// <summary>C4: a change goes to the file that is there, and a new file into the folder that is there; a new name is kept as it is.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeUsesTheNamesThatTheDestinationHas(bool isSync)
    {
        _places[A][OnMac] = _places[B][OnWindows] = null;
        _places[A][OnMac + "/" + OnMac] = _places[B][OnWindows + "/" + OnWindows] = File();
        Assert.Equal(0, Changes(Run(isSync)));

        _places[A][OnMac + "/" + OnMac] = File("22", 1);
        _places[A][OnMac + "/new " + OnMac] = null;
        _places[A][OnMac + "/new " + OnMac + "/" + OnMac] = File();
        var result = Run(isSync);

        Assert.Equal((RunOutcome.Complete, 1, 1), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal(
            [OnWindows, OnWindows + "/" + OnWindows, OnWindows + "/new " + OnMac, OnWindows + "/new " + OnMac + "/" + OnMac],
            _places[B].Keys.Order(StringComparer.Ordinal).OrderBy(k => k.Length));
        Assert.Equal("22", _places[B][OnWindows + "/" + OnWindows]!.Contents);
        Assert.Equal(0, Changes(Run(isSync)));

        _places[A].Remove(OnMac + "/" + OnMac);
        Assert.Equal((RunOutcome.Complete, 1), (Run(isSync) is var last ? last.Outcome : default, last.Removed));
        Assert.Equal((3, 3), (_places[A].Count, _places[B].Count));
    }

    /// <summary>C4: Windows can hold both forms in one folder. Which of the two is meant is not known, so neither is touched.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothFormsInOneFolderAreLeftAlone(bool isSync)
    {
        _places[A][OnMac] = File();
        _places[A][OnWindows] = File("22");
        _places[B][OnWindows] = File("333");

        var result = Run(isSync);

        Assert.All(result.Skipped, s => Assert.Equal(SkipReason.SameName, s.Reason));
        Assert.NotEmpty(result.Skipped);
        Assert.Empty(_places.WrittenRoots);
    }

    /// <summary>A name that is no valid text has no form C; it is compared as it is.</summary>
    [Fact]
    public void ANameThatIsNoValidTextIsComparedAsItIs()
    {
        Assert.Equal("A\uD800", PathNames.Key("a\uD800"));
        Assert.True(PathNames.Comparer.Equals("a\uD800", "A\uD800"));
        Assert.False(PathNames.Comparer.Equals("a\uD800", "a"));
    }

    /// <summary>TC-2 (C5): the earlier version stays, and neither it nor the new one is taken for deleted.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFileThatGrowsBeyondTheLimitIsSkipped(bool isSync)
    {
        _format = "FAT32";
        _places[A]["film"] = File();
        Assert.Equal(RunOutcome.Complete, Run(isSync).Outcome);

        _places[A]["film"] = File("22", 1, FiveGigabytes);
        _places[A]["new"] = File(size: 1L << 32);
        _places[A]["fits"] = File(size: (1L << 32) - 1);
        for (var run = 0; run < 3; run++)
        {
            var result = Run(isSync);

            Assert.Equal((RunOutcome.CompleteWithSkips, run == 0 ? 1 : 0), (result.Outcome, Changes(result)));
            Assert.Equal([(SkipReason.TooLarge, "film"), (SkipReason.TooLarge, "new")], Skips(result).Order());
        }

        Assert.Equal(["film", "fits"], _places[B].Keys);
        Assert.Equal((3, "1"), (_places[A].Count, _places[B]["film"]!.Contents));

        _format = "exFAT";
        Assert.Equal((RunOutcome.Complete, 2), (Run(isSync) is var after ? after.Outcome : default, Changes(after)));
    }

    /// <summary>C5: what is there in place of a file that is too large stays too.</summary>
    [Fact]
    public void AFolderInTheWayOfAFileThatIsTooLargeStays()
    {
        _format = "FAT32";
        _places[A]["x"] = File(size: FiveGigabytes);
        _places[B]["x"] = null;
        _places[B]["x/inside"] = File();

        Assert.Equal([(SkipReason.TooLarge, "x")], Skips(Run(false)));
        Assert.Equal(["x", "x/inside"], _places[B].Keys);
    }

    /// <summary>C5: in a two-way sync the limit is that of the side that gets the file.</summary>
    [Fact]
    public void ALargeFileIsCopiedFromTheDriveWithTheLimit()
    {
        _format = "FAT32";
        _places[B]["film"] = File(size: FiveGigabytes);

        Assert.Equal((RunOutcome.Complete, 1), (Run(true).Outcome, _places[A].Count));
    }
}
