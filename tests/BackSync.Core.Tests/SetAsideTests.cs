namespace BackSync.Core.Tests;

/// <summary>R-CPY-002: setting files aside, with real files and a fake clock.</summary>
public sealed class SetAsideTests : IDisposable
{
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private readonly string _root = Directory.CreateTempSubdirectory("backsync-aside-").FullName;
    private readonly string _original;
    private readonly string _backup;
    private readonly FileMover _mover = new();
    private readonly SetAsideRule _rule = new(Guid.NewGuid(), "Photos", Noon, 30);

    public SetAsideTests()
    {
        _original = Directory.CreateDirectory(Path.Combine(_root, "original")).FullName;
        _backup = Directory.CreateDirectory(Path.Combine(_root, "backup")).FullName;
    }

    public void Dispose() => Directory.Delete(_root, true);

    private static void Write(string root, string path, string contents)
    {
        var full = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, contents);
    }

    private string Read(string path) => File.ReadAllText(Path.Combine(_backup, path));

    private static SetAsideRule At(SetAsideRule rule, double days) => rule with { RunUtc = Noon.AddDays(days) };

    /// <summary>TC-1 (C1, C2, C6): a replaced and a removed file are listed, and brought back.</summary>
    [Fact]
    public void ReplacedAndRemovedFilesAreListedAndBroughtBack()
    {
        Write(_original, "photos/a", "a2");
        Write(_backup, "photos/a", "a1");
        Write(_backup, "photos/old/b", "b1");

        _mover.CopyFile(_original, _backup, "photos/a", _rule, default);
        _mover.RemoveFile(_backup, "photos/old/b", _rule);

        Assert.False(File.Exists(Path.Combine(_backup, "photos", "old", "b")));
        var listed = _mover.SetAside.List(_backup);
        Assert.Equal(
            [("photos/a", SetAsideReason.Replaced), ("photos/old/b", SetAsideReason.Removed)],
            listed.Select(f => (f.Path, f.Reason)).Order());
        Assert.All(listed, f => Assert.Equal((Noon, "Photos", _rule.TaskId, 30, 2L), (f.TimeUtc, f.TaskName, f.TaskId, f.KeepDays, f.Size)));
        Assert.True(File.Exists(Path.Combine(_backup, ".backsync", "removed", listed[0].Folder, "photos", "a")));

        Write(_backup, "photos/old/b", "b2");
        foreach (var file in listed)
        {
            _mover.SetAside.BringBack(_backup, file, At(_rule, 1));
        }

        Assert.Equal(("a1", "b1"), (Read("photos/a"), Read("photos/old/b")));
        var between = _mover.SetAside.List(_backup);
        Assert.Equal(
            [("photos/a", "a2"), ("photos/old/b", "b2")],
            between.Select(f => (f.Path, Read($".backsync/removed/{f.Folder}/{f.Path}"))).Order());
        Assert.All(between, f => Assert.Equal((SetAsideReason.BroughtBack, Noon.AddDays(1)), (f.Reason, f.TimeUtc)));
    }

    /// <summary>TC-2 (C3): there after 30 days, gone after 31, with the folders that held them.</summary>
    [Fact]
    public void FilesAreDeletedOnceTheyAreOlderThanTheTaskKeepsThem()
    {
        Write(_backup, "photos/a", "a");
        Write(_backup, "b", "b");
        _mover.RemoveFile(_backup, "photos/a", _rule);
        _mover.RemoveFile(_backup, "b", At(_rule, 10));

        _mover.SetAside.Expire(_backup, Noon.AddDays(30), _ => 30);
        Assert.Equal(2, _mover.SetAside.List(_backup).Count);

        _mover.SetAside.Expire(_backup, Noon.AddDays(31), _ => 30);
        var left = Assert.Single(_mover.SetAside.List(_backup));
        Assert.Equal("b", left.Path);
        Assert.Equal(2, Directory.GetFileSystemEntries(Path.Combine(_backup, ".backsync", "removed")).Length);
    }

    /// <summary>C3: what counts is what the task says now; a task that is gone, or keeps nothing now, deletes nothing early.</summary>
    [Theory]
    [InlineData(90, 31, true)]
    [InlineData(7, 8, false)]
    [InlineData(null, 30, true)]
    [InlineData(null, 31, false)]
    [InlineData(0, 30, true)]
    [InlineData(0, 31, false)]
    public void TheTaskDecidesHowLong(int? keepsNow, int days, bool isThere)
    {
        Write(_backup, "a", "a");
        _mover.RemoveFile(_backup, "a", _rule);

        _mover.SetAside.Expire(_backup, Noon.AddDays(days), _ => keepsNow);

        Assert.Equal(isThere, _mover.SetAside.List(_backup).Count == 1);
    }

    /// <summary>TC-2 (C4): with keepDays 0 files are replaced and removed directly.</summary>
    [Fact]
    public void WithKeepDaysZeroNothingIsSetAside()
    {
        var rule = _rule with { KeepDays = 0 };
        Write(_original, "a", "a2");
        Write(_backup, "a", "a1");
        Write(_backup, "b", "b");
        File.SetAttributes(Path.Combine(_backup, "a"), FileAttributes.ReadOnly);

        _mover.CopyFile(_original, _backup, "a", rule, default);
        _mover.RemoveFile(_backup, "b", rule);

        Assert.Equal("a2", Read("a"));
        Assert.Single(Directory.GetFileSystemEntries(_backup));
        Assert.Empty(_mover.SetAside.List(_backup));
    }

    /// <summary>C6: what is brought back sets a present file aside also when the task keeps nothing.</summary>
    [Fact]
    public void BringingBackNeverLosesThePresentFile()
    {
        Write(_backup, "a", "a1");
        _mover.RemoveFile(_backup, "a", _rule);
        Write(_backup, "a", "a2");

        _mover.SetAside.BringBack(_backup, _mover.SetAside.List(_backup)[0], _rule with { KeepDays = 0 });

        Assert.Equal("a1", Read("a"));
        var present = Assert.Single(_mover.SetAside.List(_backup));
        Assert.Equal((SetAsideReason.BroughtBack, 30), (present.Reason, present.KeepDays));
        _mover.SetAside.Expire(_backup, Noon.AddDays(30), _ => 7);
        Assert.Single(_mover.SetAside.List(_backup));
    }

    /// <summary>R-SYN-002.V1: what the first match replaced stays 30 days, also when the task keeps files for fewer days.</summary>
    [Theory]
    [InlineData(0, 0, 30)]
    [InlineData(7, 7, 30)]
    [InlineData(90, 7, 90)]
    public void WhatTheFirstMatchReplacedStaysThirtyDaysAtLeast(int keeps, int keepsNow, int days)
    {
        Write(_original, "a", "a2");
        Write(_backup, "a", "a1");
        _mover.CopyFile(_original, _backup, "a", (_rule with { KeepDays = keeps }).ForFirstMatch(), default);

        _mover.SetAside.Expire(_backup, Noon.AddDays(days), _ => keepsNow);
        Assert.Equal(SetAsideReason.Matched, Assert.Single(_mover.SetAside.List(_backup)).Reason);

        _mover.SetAside.Expire(_backup, Noon.AddDays(days + 1), _ => keepsNow);
        Assert.Empty(_mover.SetAside.List(_backup));
    }

    /// <summary>TC-2 (C3), R-SAF-001.C4: what an answer or "Put them back" set aside keeps the days stored with it.</summary>
    [Theory]
    [InlineData(7, 7, 30)]
    [InlineData(0, 7, 30)]
    [InlineData(7, 0, 30)]
    [InlineData(90, 90, 90)]
    [InlineData(90, 7, 90)]
    public void WhatIsKeptThirtyDaysAtLeastDoesNotFollowTheTask(int keeps, int keepsNow, int days)
    {
        Write(_original, "a", "a2");
        Write(_backup, "a", "a1");
        Write(_backup, "b", "b");
        var rule = (_rule with { KeepDays = keeps }).AtLeastThirtyDays();
        _mover.CopyFile(_original, _backup, "a", rule, default);
        _mover.RemoveFile(_backup, "b", rule);

        _mover.SetAside.Expire(_backup, Noon.AddDays(days), _ => keepsNow);
        Assert.Equal(
            [("a", SetAsideReason.Replaced), ("b", SetAsideReason.Removed)],
            _mover.SetAside.List(_backup).Select(f => (f.Path, f.Reason)));

        _mover.SetAside.Expire(_backup, Noon.AddDays(days + 1), _ => keepsNow);
        Assert.Empty(_mover.SetAside.List(_backup));
    }

    /// <summary>
    /// C3: a line of an earlier version does not say whether its days count. It may be of an answer, so the file stays
    /// for the longer of its own days and the task's.
    /// </summary>
    [Theory]
    [InlineData(7, 30)]
    [InlineData(0, 30)]
    [InlineData(90, 90)]
    public void AFileOfAnEarlierVersionIsNotDeletedEarly(int keepsNow, int days)
    {
        Write(_backup, "a", "a");
        _mover.RemoveFile(_backup, "a", _rule);
        ChangeLine(line => line.Remove("HasOwnDays"));

        _mover.SetAside.Expire(_backup, Noon.AddDays(days), _ => keepsNow);
        Assert.Single(_mover.SetAside.List(_backup));

        _mover.SetAside.Expire(_backup, Noon.AddDays(days + 1), _ => keepsNow);
        Assert.Empty(_mover.SetAside.List(_backup));
    }

    /// <summary>C3: a line without its days, its time or a reason that is known never makes a file go early.</summary>
    [Theory]
    [InlineData("KeepDays", null)]
    [InlineData("KeepDays", 0)]
    [InlineData("KeepDays", -1)]
    [InlineData("TimeUtc", null)]
    [InlineData("Reason", "SomethingNew")]
    [InlineData("HasOwnDays", "perhaps")]
    public void ALineWithAValueMissingOrUnknownDeletesNothingEarly(string name, object? value)
    {
        Write(_backup, "a", "a");
        _mover.RemoveFile(_backup, "a", _rule.AtLeastThirtyDays());
        ChangeLine(line =>
        {
            line.Remove(name);
            if (value is not null)
            {
                line[name] = System.Text.Json.JsonSerializer.SerializeToNode(value);
            }
        });

        foreach (var keepsNow in (int?[])[7, 0, null])
        {
            _mover.SetAside.Expire(_backup, Noon.AddDays(30), _ => keepsNow);
        }

        Assert.Single(Directory.GetFiles(Path.Combine(_backup, ".backsync", "removed"), "a", SearchOption.AllDirectories));
    }

    private void ChangeLine(Action<System.Text.Json.Nodes.JsonObject> change)
    {
        var list = Assert.Single(Directory.GetFiles(Path.Combine(_backup, ".backsync", "removed"), "*.jsonl"));
        var line = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(list))!.AsObject();
        change(line);
        File.WriteAllText(list, line.ToJsonString() + "\n");
    }

    /// <summary>Two files of one path and one time, as when a run and the user act in the same second, are both kept.</summary>
    [Fact]
    public void AFileNeverTakesThePlaceOfOneSetAsideBefore()
    {
        foreach (var contents in (string[])["1", "2", "3"])
        {
            Write(_backup, "a", contents);
            _mover.RemoveFile(_backup, "a", _rule);
        }

        Assert.Equal(["1", "2", "3"], _mover.SetAside.List(_backup).Select(f => Read($".backsync/removed/{f.Folder}/a")).Order());
    }

    /// <summary>TC-1 (C8): a path that leads through a link inside the set-aside files is none, wherever the link leads.</summary>
    [Fact]
    public void ARecordThatLeadsThroughALinkIsIgnored()
    {
        Write(_original, "precious", "x");
        Write(_backup, "b", "b");
        _mover.RemoveFile(_backup, "b", _rule);
        var removed = Path.Combine(_backup, ".backsync", "removed");
        var folder = Assert.Single(_mover.SetAside.List(_backup)).Folder;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(removed, folder, "link"), _original);
            File.CreateSymbolicLink(Path.Combine(removed, folder, "file"), Path.Combine(_original, "precious"));
        }
        catch (IOException) when (OperatingSystem.IsWindows())
        {
            return; // Windows lets only administrators and developers make links
        }

        var list = Path.Combine(removed, folder + ".jsonl");
        var line = File.ReadAllText(list);
        foreach (var path in (string[])["link/precious", "file"])
        {
            File.AppendAllText(list, line.Replace("\"b\"", $"\"{path}\"", StringComparison.Ordinal));
        }

        var kept = Assert.Single(_mover.SetAside.List(_backup));
        Assert.Equal("b", kept.Path);
        Assert.Throws<FileNotFoundException>(() => _mover.SetAside.BringBack(_backup, kept with { Path = "link/precious" }, _rule));
        _mover.SetAside.Delete(_backup, [kept with { Path = "link/precious" }, kept with { Path = "file" }]);
        _mover.SetAside.Expire(_backup, Noon.AddDays(99), _ => 30);

        Assert.Equal("x", File.ReadAllText(Path.Combine(_original, "precious")));
    }

    /// <summary>The list is read from a drive that others can write to: a path in it never leads out of the set-aside files.</summary>
    [Theory]
    [InlineData("../../../precious")]
    [InlineData("a/../../../../precious")]
    [InlineData("/precious")]
    [InlineData("")]
    public void ARecordThatLeadsElsewhereIsIgnored(string path)
    {
        Write(_backup, "precious", "x");
        Write(_backup, "b", "b");
        _mover.RemoveFile(_backup, "b", _rule);
        var list = Assert.Single(Directory.GetFiles(Path.Combine(_backup, ".backsync", "removed")));
        File.AppendAllText(list, "{ torn\n" + File.ReadAllText(list).Replace("\"b\"", $"\"{path}\"", StringComparison.Ordinal));

        Assert.Equal("b", Assert.Single(_mover.SetAside.List(_backup)).Path);
        _mover.SetAside.Expire(_backup, Noon.AddDays(99), _ => 30);

        Assert.True(File.Exists(Path.Combine(_backup, "precious")));
    }

    [Fact]
    public void AFileThatCannotBeSetAsideStaysWhereItIs()
    {
        Write(_original, "a", "a2");
        Write(_backup, "a", "a1");
        Write(_backup, ".backsync", "a file in the way");

        Assert.ThrowsAny<IOException>(() => _mover.CopyFile(_original, _backup, "a", _rule, default));
        Assert.ThrowsAny<IOException>(() => _mover.RemoveFile(_backup, "a", _rule));

        Assert.Equal("a1", Read("a"));
    }

    /// <summary>A file in use is tried again and again; each try must leave nothing behind.</summary>
    [Fact]
    public void ATryThatFailsLeavesNothingBehind()
    {
        Write(_original, "photos/a", "a2");
        Write(_backup, "photos/a", "a1");
        var mover = new FileMover(new Stuck());

        Assert.Throws<IOException>(() => mover.CopyFile(_original, _backup, "photos/a", _rule, default));

        Assert.Equal("a1", Read("photos/a"));
        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(_backup, ".backsync", "removed")));
        Assert.Single(Directory.GetFileSystemEntries(Path.Combine(_backup, "photos")));
    }

    private sealed class Stuck : DestinationFiles
    {
        public override void Move(string from, string to, bool overwrite) => throw new IOException("Refused.");
    }
}
