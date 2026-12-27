namespace BackSync.Core.Tests;

public class AppStartTests
{
    /// <summary>R-RUN-001.C1: only what BackSync has written itself keeps the window closed; whatever else is given opens it.</summary>
    [Theory]
    [InlineData(AppStart.Open)]
    [InlineData(AppStart.Open, "--fail")]
    [InlineData(AppStart.Open, "tray")]
    [InlineData(AppStart.Tray, StartWithWindows.InTray)]
    [InlineData(AppStart.Tray, "--TRAY")]
    [InlineData(AppStart.Install, "--install")]
    [InlineData(AppStart.Remove, "--remove")]
    public void TheFirstWordSaysWhatItIsFor(AppStart expected, params string[] arguments) =>
        Assert.Equal(expected, AppStarts.Of(arguments));
}
