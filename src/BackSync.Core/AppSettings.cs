namespace BackSync.Core;

/// <summary>What holds for all tasks together, and is remembered over a restart.</summary>
/// <param name="PausedSinceUtc">Since when "Pause everything" holds back the runs that nobody asked for; null when it does not.</param>
/// <param name="IsPauseReminded">The user was reminded of this pause.</param>
/// <param name="IsEasyOnBattery">Large copies wait while the battery is low (R-RUN-001.C6).</param>
public sealed record AppSettings(DateTime? PausedSinceUtc = null, bool IsPauseReminded = false, bool IsEasyOnBattery = true)
{
    public bool IsPaused => PausedSinceUtc is not null;
}
