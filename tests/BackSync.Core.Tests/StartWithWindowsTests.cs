namespace BackSync.Core.Tests;

/// <summary>R-RUN-001.TC-3 (C1, C8 to C10): what Windows starts, and who may change it.</summary>
public class StartWithWindowsTests
{
    private static readonly string Program = Path.GetFullPath("/users/Ann & Bob/Programs/BackSync/BackSync.exe");

    private readonly FakeStartEntry _entry = new();

    [Fact]
    public void TheCommandIsQuotedAndStartsInTheTray() =>
        Assert.Equal($"\"{Program}\" --tray", StartWithWindows.CommandFor(Program));

    [Fact]
    public void TheUserSwitchesItOffAndOn()
    {
        _entry.Command = StartWithWindows.CommandFor(Program);
        var start = Start();
        Assert.Equal((StartState.On, true), (start.State, start.CanChange));

        start.Change(false);
        Assert.Equal((StartState.Off, null), (start.State, _entry.Command));

        start.Change(true);
        Assert.Equal((StartState.On, StartWithWindows.CommandFor(Program)), (start.State, _entry.Command));
    }

    /// <summary>The switch in Windows wins, is shown, and is not touched.</summary>
    [Theory]
    [InlineData(new byte[] { 2, 0, 0, 0 }, StartState.On)]
    [InlineData(new byte[] { 6, 0, 0, 0 }, StartState.On)]
    [InlineData(new byte[] { 3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8 }, StartState.OffInWindows)]
    [InlineData(new byte[] { 7 }, StartState.OffInWindows)]
    [InlineData(new byte[0], StartState.On)]
    [InlineData(null, StartState.On)]
    public void TheSwitchInWindowsIsRespected(byte[]? noted, StartState expected)
    {
        (_entry.Command, _entry.Switch) = (StartWithWindows.CommandFor(Program), noted);
        var start = Start();
        start.Refresh();

        Assert.Equal((expected, 0), (start.State, _entry.Writes));
        Assert.Same(noted, _entry.Switch);
    }

    [Theory]
    [InlineData("\"/gone/Back Sync/BackSync.exe\" --tray", StartState.Lost, "/gone/Back Sync/BackSync.exe")]
    [InlineData("/gone/Back Sync/BackSync.exe --tray", StartState.Lost, "/gone/Back Sync/BackSync.exe")]
    [InlineData("\"/other/BackSync.exe\" --tray", StartState.Elsewhere, "/other/BackSync.exe")]
    [InlineData("\"/other/BackSync.exe", StartState.Elsewhere, "/other/BackSync.exe")]
    [InlineData("", StartState.Lost, "")]
    public void AnEntryThatLeadsElsewhereOrNowhereIsNoticed(string command, StartState expected, string target)
    {
        _entry.Command = command;
        var start = Start();

        Assert.Equal((expected, target, 0), (start.State, start.Target, _entry.Writes));
    }

    /// <summary>A build in a bin folder, or a copy that was moved, shows what is true and changes nothing.</summary>
    [Theory]
    [InlineData("/src/bin/Debug/BackSync.exe")]
    [InlineData(null)]
    public void OnlyTheInstalledProgramMayChangeIt(string? running)
    {
        _entry.Command = StartWithWindows.CommandFor(Program);
        var start = Start(running);

        Assert.Equal((StartState.On, false), (start.State, start.CanChange));
        Assert.Throws<InvalidOperationException>(() => start.Change(false));
        Assert.Equal(0, _entry.Writes);
    }

    private StartWithWindows Start() => Start(Program);

    private StartWithWindows Start(string? running) =>
        new(_entry, Program, running, p => p == Program || p.StartsWith("/other/", StringComparison.Ordinal));
}
