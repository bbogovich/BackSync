namespace BackSync.Core;

/// <summary>What BackSync was started for.</summary>
public enum AppStart
{
    /// <summary>By the user: its window opens.</summary>
    Open,

    /// <summary>By Windows, or after an update: only the icon beside the clock (R-RUN-001.C1).</summary>
    Tray,

    /// <summary>To install the version in its folder, or to update to it (R-RUN-004).</summary>
    Install,

    Remove,
}

public static class AppStarts
{
    /// <summary>The list of installed apps calls BackSync with this word when the user uninstalls it there.</summary>
    public const string ToRemove = "--remove";

    private const string ToInstall = "--install";

    /// <summary>Only the first word counts; what is not known opens the window, as a start by the user does.</summary>
    public static AppStart Of(IReadOnlyList<string> arguments) => (arguments.Count > 0 ? arguments[0].ToLowerInvariant() : null) switch
    {
        StartWithWindows.InTray => AppStart.Tray,
        ToInstall => AppStart.Install,
        ToRemove => AppStart.Remove,
        _ => AppStart.Open,
    };
}
