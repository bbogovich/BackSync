namespace BackSync.Core;

/// <summary>Where the computer gets its power from.</summary>
/// <param name="IsOnMains">True also when it is not known.</param>
/// <param name="Percent">What is left in the battery; null when there is none or it is not known.</param>
public readonly record struct PowerNow(bool IsOnMains, int? Percent = null);

/// <summary>The power of the computer (A-WIN-1).</summary>
public interface IPower
{
    /// <summary>The source or the charge is not what it was. It is told on any thread.</summary>
    event Action? Changed;

    PowerNow Now { get; }

    /// <summary>Whether the computer must not go to sleep by itself. The screen may still go dark.</summary>
    void KeepAwake(bool isNeeded);
}
