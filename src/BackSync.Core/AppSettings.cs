namespace BackSync.Core;

/// <summary>What holds for all tasks together, and is remembered over a restart.</summary>
/// <param name="PausedSinceUtc">Since when "Pause everything" holds back the runs that nobody asked for; null when it does not.</param>
/// <param name="IsPauseReminded">The user was reminded of this pause.</param>
/// <param name="IsEasyOnBattery">Large copies wait while the battery is low (R-RUN-001.C6).</param>
public sealed record AppSettings(DateTime? PausedSinceUtc = null, bool IsPauseReminded = false, bool IsEasyOnBattery = true)
{
    /// <summary>How long new tasks are suggested to keep files that were removed or replaced; 0 for not at all.</summary>
    public int KeepDays { get; init; } = TaskSetup.KeepDays;

    /// <summary>What every task leaves out because of its name.</summary>
    public LeaveOutRules LeaveOut { get; init; } = LeaveOutRules.Standard;

    /// <summary>Tells the copies of the settings on a drive apart (R-DAT-001.C4); null until the first is written.</summary>
    public Guid? ComputerId { get; init; }

    public bool IsPaused => PausedSinceUtc is not null;
}
