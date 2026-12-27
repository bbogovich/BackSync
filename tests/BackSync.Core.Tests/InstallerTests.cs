namespace BackSync.Core.Tests;

/// <summary>R-RUN-004.TC-1 to TC-3, on real folders and with a made-up Windows.</summary>
public sealed class InstallerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("backsync-install-").FullName;
    private readonly FakeHost _host = new();
    private readonly FakeStartEntry _start = new();
    private readonly List<string> _moves = [];
    private int _dataDeleted;
    private int _waits;

    /// <summary>Which rename does not work, from its beginning: "BackSync.new" for that of the new version.</summary>
    private string? _stuck;

    private string Folder => Path.Combine(_root, "Programs", "BackSync");

    private string Program => Path.Combine(Folder, "BackSync.exe");

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void TheFirstInstallationCopiesRegistersAndStartsWithWindows()
    {
        var installer = From(Make("1.0.0"));
        Assert.Equal(new InstallOffer(InstallKind.Install, null), installer.Look());
        List<double> steps = [];

        Assert.Equal(InstallOutcome.Done, installer.Install(new Steps(steps.Add)).Outcome);

        Assert.Equal(["BackSync.exe", "BackSync.files.txt", "de/words.dll", "lib.dll"], Files(Folder));
        Assert.Equal(StartWithWindows.CommandFor(Program), _start.Command);
        Assert.Equal(["register 1.0.0", "start BackSync open, 1.0.0"], _host.Said);
        Assert.Equal(1, steps[^1]);
        Assert.Equal(["BackSync"], Folders());
        Assert.Equal(InstallKind.Again, installer.Look().Kind);
        Assert.Equal(InstallKind.Again, From(Folder).Look().Kind);
    }

    /// <summary>The program does not stop before the new one lies there whole, and comes back beside the clock.</summary>
    [Fact]
    public void AnUpdateStopsTheProgramOnlyForTheExchange()
    {
        Install("1.0.0");
        _host.WhenAsked = () =>
        {
            Assert.Equal("1.0.0", File.ReadAllText(Program));
            Assert.Equal("1.1.0", File.ReadAllText(Path.Combine(Folder + ".new", "BackSync.exe")));
        };
        var installer = From(Make("1.1.0", "new.dll"));
        Assert.Equal(new InstallOffer(InstallKind.Update, new Version(1, 0, 0)), installer.Look());

        Assert.Equal(InstallOutcome.Done, installer.Install().Outcome);

        Assert.Equal(["end", "register 1.1.0", "start BackSync tray, 1.1.0"], _host.Said);
        Assert.Equal(["BackSync.exe", "BackSync.files.txt", "new.dll"], Files(Folder)); // nothing of the old one is left
        Assert.Equal(["BackSync"], Folders());
    }

    [Fact]
    public void AProgramThatDidNotRunIsNotStartedByAnUpdate()
    {
        Install("1.0.0");
        _host.IsRunning = false;

        Assert.Equal(InstallOutcome.Done, From(Make("1.1.0")).Install().Outcome);

        Assert.Equal(["register 1.1.0"], _host.Said);
    }

    /// <summary>R-RUN-001.C9: off stays off, whichever switch was used.</summary>
    [Fact]
    public void AnUpdateNeverSwitchesStartingWithWindowsOnAgain()
    {
        Install("1.0.0");
        _start.Command = null;
        From(Make("1.1.0")).Install();
        Assert.Null(_start.Command);

        byte[] off = [3, 0, 0, 0];
        (_start.Command, _start.Switch) = (StartWithWindows.CommandFor(Program), off);
        var before = _start.Writes;
        From(Make("1.2.0")).Install();
        Assert.Same(off, _start.Switch);
        Assert.Equal(before, _start.Writes);
    }

    /// <summary>Installed again after the program was moved away: its entry is right again, and one that was off stays off.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMovedProgramCanBeInstalledAgain(bool wasOn)
    {
        Install("1.0.0");
        Directory.Move(Folder, Path.Combine(_root, "elsewhere"));
        _start.Command = wasOn ? "\"/an old place/BackSync.exe\" --tray" : null;

        Assert.Equal(InstallOutcome.Done, From(Make("1.0.0")).Install().Outcome);

        Assert.Equal(wasOn ? StartWithWindows.CommandFor(Program) : null, _start.Command);
    }

    [Fact]
    public void ABusyProgramIsNotEndedByForce()
    {
        Install("1.0.0");
        _host.Ends = false;

        Assert.Equal(InstallOutcome.StillRunning, From(Make("1.1.0")).Install().Outcome);

        Assert.Equal(["end"], _host.Said);
        Assert.InRange(_waits, 100, 200);
        Assert.Equal(("1.0.0", 0), (File.ReadAllText(Program), _moves.Count));
        Assert.Equal(["BackSync"], Folders());
    }

    [Theory]
    [InlineData("BackSync")]
    [InlineData("BackSync.new")]
    public void AnExchangeThatFailsLeavesTheOldVersionWorking(string stuck)
    {
        Install("1.0.0");
        _stuck = stuck;

        var result = From(Make("1.1.0")).Install();

        Assert.Equal(InstallOutcome.Failed, result.Outcome);
        Assert.IsType<IOException>(result.Error);
        Assert.Equal("1.0.0", File.ReadAllText(Program));
        Assert.Equal(["end", "start BackSync tray, 1.0.0"], _host.Said);
        Assert.Equal(["BackSync"], Folders());
    }

    [Fact]
    public void AnUpdateThatWindowsDoesNotTakeIsUndone()
    {
        Install("1.0.0");
        _host.RegisterFails = new UnauthorizedAccessException();

        Assert.Equal(InstallOutcome.Failed, From(Make("1.1.0")).Install().Outcome);

        Assert.Equal(["end", "register 1.0.0", "start BackSync tray, 1.0.0"], _host.Said);
        Assert.Equal(["BackSync"], Folders());
        Assert.NotNull(_start.Command);
    }

    [Fact]
    public void AFirstInstallationThatFailsLeavesNothing()
    {
        _host.RegisterFails = new UnauthorizedAccessException();

        Assert.Equal(InstallOutcome.Failed, From(Make("1.0.0")).Install().Outcome);

        Assert.Empty(Folders());
        Assert.Null(_start.Command);
        Assert.False(_host.IsRegistered);
        Assert.False(_host.IsRunning);
    }

    /// <summary>A copy that is cancelled, or of which a file is missing, touches nothing that is there.</summary>
    [Fact]
    public void ACopyThatIsCutShortTouchesNothing()
    {
        Install("1.0.0");
        using var cancel = new CancellationTokenSource();
        var installer = From(Make("1.1.0"));
        Assert.Equal(InstallOutcome.Failed, installer.Install(new Steps(_ => cancel.Cancel()), cancel.Token).Outcome);

        Assert.Equal((0, "1.0.0"), (_host.Said.Count, File.ReadAllText(Program)));
        Assert.Equal(["BackSync"], Folders());

        var source = Make("1.2.0");
        File.Delete(Path.Combine(source, "lib.dll"));
        Assert.Equal(InstallKind.Incomplete, From(source).Look().Kind);
        Assert.Equal(InstallOutcome.Failed, From(source).Install().Outcome);
        Assert.Equal((0, "1.0.0"), (_host.Said.Count, File.ReadAllText(Program)));
    }

    /// <summary>The computer went off between the two renames, or before the old version was deleted.</summary>
    [Fact]
    public void WhatWasLeftHalfDoneIsPutInOrder()
    {
        Install("1.0.0");
        Directory.Move(Folder, Folder + ".old");
        Directory.CreateDirectory(Folder + ".new");
        File.WriteAllText(Path.Combine(Folder + ".new", "lib.dll"), "half");
        _start.Command = null;

        Assert.Equal(InstallOutcome.Done, From(Make("1.1.0")).Install().Outcome);
        Assert.Equal(("1.1.0", null), (File.ReadAllText(Program), _start.Command));
        Assert.Equal(["BackSync"], Folders());

        Copy(Make("1.0.0"), Folder + ".old");
        Assert.Equal(InstallOutcome.Done, From(Make("1.2.0")).Install().Outcome);
        Assert.Equal("1.2.0", File.ReadAllText(Program));
        Assert.Equal(["BackSync"], Folders());
    }

    /// <summary>What the user has put there is not BackSync's to delete.</summary>
    [Fact]
    public void AFileOfTheUserInTheFolderIsCarriedOver()
    {
        Install("1.0.0");
        File.WriteAllText(Path.Combine(Folder, "my notes.txt"), "mine");
        Directory.CreateDirectory(Path.Combine(Folder, "de", "mine"));
        File.WriteAllText(Path.Combine(Folder, "de", "mine", "letter.txt"), "mine too");

        Assert.Equal(InstallOutcome.Done, From(Make("1.1.0")).Install().Outcome);

        Assert.Equal("mine", File.ReadAllText(Path.Combine(Folder, "my notes.txt")));
        Assert.Equal("mine too", File.ReadAllText(Path.Combine(Folder, "de", "mine", "letter.txt")));
        Assert.Equal(["BackSync"], Folders());
    }

    /// <summary>An older version could not read the data of the newer one.</summary>
    [Fact]
    public void AnOlderVersionDoesNotReplaceANewerOne()
    {
        Install("1.10.0");
        var installer = From(Make("1.9.0"));

        Assert.Equal(new InstallOffer(InstallKind.Newer, new Version(1, 10, 0)), installer.Look());
        Assert.Equal(InstallOutcome.Failed, installer.Install().Outcome);
        Assert.Equal((0, "1.10.0"), (_host.Said.Count, File.ReadAllText(Program)));
    }

    /// <summary>A list that is missing, or that leads out of the folder, is not followed.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("BackSync 1.0.0\nlib.dll\n")]
    [InlineData("BackSync 1.0.0\nBackSync.exe\n../secret.txt\n")]
    [InlineData("BackSync 1.0.0\nBackSync.exe\n/etc/secret.txt\n")]
    [InlineData("BackSync 1.0.0\nBackSync.exe\nC:\\secret.txt\n")]
    [InlineData("BackSync 1.0.0\nBackSync.exe\na\" & b.txt\n")]
    [InlineData("Another 1.0.0\nBackSync.exe\n")]
    [InlineData("")]
    public void OnlyAWholeBackSyncIsInstalled(string? list)
    {
        var source = Make("1.0.0");
        File.Delete(Path.Combine(source, ProgramList.FileName));
        if (list is not null)
        {
            File.WriteAllText(Path.Combine(source, ProgramList.FileName), list);
        }

        Assert.Equal(InstallKind.Incomplete, From(source).Look().Kind);
        Assert.Equal(InstallOutcome.Failed, From(source).Install().Outcome);
        Assert.Empty(Folders());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARemovalTakesTheProgramAndKeepsTheDataUnlessAsked(bool withData)
    {
        Install("1.0.0");

        var result = From(Folder).Remove(withData);

        Assert.Equal((InstallOutcome.Done, !withData), (result.Outcome, result.IsDataKept));
        Assert.Equal(["end", "unregister", "delete BackSync, 4"], _host.Said);
        Assert.Null(_start.Command);
        Assert.Equal(withData ? 1 : 0, _dataDeleted);
    }

    [Fact]
    public void ARemovalWaitsForTheProgramAndOtherwiseChangesNothing()
    {
        Install("1.0.0");
        _host.Ends = false;

        Assert.Equal(InstallOutcome.StillRunning, From(Folder).Remove(true).Outcome);

        Assert.Equal(["end"], _host.Said);
        Assert.NotNull(_start.Command);
        Assert.Equal(0, _dataDeleted);
    }

    /// <summary>BackSync stays in the list of Windows, so that the user can try again.</summary>
    [Fact]
    public void ARemovalThatFailsCanBeTriedAgain()
    {
        Install("1.0.0");
        _start.Fails = new UnauthorizedAccessException();
        Assert.Equal(InstallOutcome.Failed, From(Folder).Remove(false).Outcome);
        Assert.True(_host.IsRegistered);

        _start.Fails = null;
        Assert.Equal(InstallOutcome.Done, From(Folder).Remove(false).Outcome);
    }

    [Fact]
    public void DataThatCannotBeDeletedIsSaid()
    {
        Install("1.0.0");
        var installer = new Installer(_host, _start, Folder, Folder, () => throw new IOException("in use"), _ => { });

        var result = installer.Remove(true);

        Assert.Equal((InstallOutcome.Done, true), (result.Outcome, result.IsDataKept));
        Assert.NotNull(result.Error);
    }

    /// <summary>Each file by its name and only empty folders, so a file of the user stays.</summary>
    [Fact]
    public void TheScriptDeletesWhatIsOnTheListAndNothingElse()
    {
        var script = ProgramList.Read(Make("1.0.0", "a/b/c.dll"))!.DeleteScript("PLACE");

        Assert.Contains("\r\ndel /f /q \"%PLACE%\\a\\b\\c.dll\" 2>nul\r\n", script, StringComparison.Ordinal);
        Assert.Contains("\r\nrd \"%PLACE%\\a\\b\" 2>nul\r\nrd \"%PLACE%\\a\" 2>nul\r\nrd \"%PLACE%\" 2>nul\r\n", script, StringComparison.Ordinal);
        Assert.DoesNotContain("/s", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("*", script, StringComparison.Ordinal);
        Assert.True(script.IndexOf("goto ended", StringComparison.Ordinal) < script.IndexOf("c.dll", StringComparison.Ordinal));
    }

    private void Install(string version)
    {
        Assert.Equal(InstallOutcome.Done, From(Make(version)).Install().Outcome);
        _host.Said.Clear();
        _moves.Clear();
        _waits = 0;
    }

    private Installer From(string source) => new(
        _host, _start, source, Folder, () => _dataDeleted++, _ => _waits++,
        (from, to) =>
        {
            if (Path.GetFileName(from) == _stuck && Path.GetFileName(to) != "elsewhere")
            {
                throw new IOException("in use");
            }

            _moves.Add(Path.GetFileName(from));
            Directory.Move(from, to);
        });

    private string Make(string version, params string[] more)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "from " + version + more.Length)).FullName;
        string[] files = more.Length > 0 ? ["BackSync.exe", .. more] : ["BackSync.exe", "lib.dll", "de/words.dll"];
        foreach (var file in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, file))!);
            File.WriteAllText(Path.Combine(folder, file), version);
        }

        File.WriteAllText(Path.Combine(folder, "not on the list.txt"), "");
        File.WriteAllLines(Path.Combine(folder, ProgramList.FileName), ["BackSync " + version, .. files, ProgramList.FileName]);
        return folder;
    }

    private static void Copy(string from, string to)
    {
        foreach (var file in Files(from))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(to, file))!);
            File.Copy(Path.Combine(from, file), Path.Combine(to, file));
        }
    }

    private static string[] Files(string folder) =>
        [.. Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(folder, f)).Order(StringComparer.Ordinal)];

    private string[] Folders() => Directory.Exists(Path.GetDirectoryName(Folder))
        ? [.. Directory.GetDirectories(Path.GetDirectoryName(Folder)!).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)] : [];

    private sealed class Steps(Action<double> take) : IProgress<double>
    {
        public void Report(double value) => take(value);
    }
}
