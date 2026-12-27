using System.ComponentModel;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Settings (SCR-SET-01); so far the one for the battery (E4). A change applies at once.</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly Scheduler _scheduler;
    private bool _isEasyOnBattery;

    public SettingsViewModel(Scheduler scheduler)
    {
        _scheduler = scheduler;
        _isEasyOnBattery = scheduler.IsEasyOnBattery;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Whether large copies wait while the battery is low (R-RUN-001.C6).</summary>
    public bool IsEasyOnBattery
    {
        get => _isEasyOnBattery;
        set
        {
            if (value != _isEasyOnBattery)
            {
                Saving = SaveAsync(value);
            }
        }
    }

    /// <summary>What went wrong with the last change, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The last change, until it is saved.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    private async Task SaveAsync(bool isEasy)
    {
        var before = _isEasyOnBattery;
        (_isEasyOnBattery, Problem) = (isEasy, null);
        try
        {
            await Task.Run(() => _scheduler.GoEasyOnBattery(isEasy));
        }
        catch (Exception)
        {
            (_isEasyOnBattery, Problem) = (before, Texts.NotSavedProblem.Text);
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
    }
}
