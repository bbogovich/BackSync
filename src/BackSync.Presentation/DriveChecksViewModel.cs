using System.ComponentModel;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The checks of all drives and network places, what they found, and the reminder (R-HLT-003).</summary>
/// <param name="notifier">Told of a drive that has not been checked for 6 months (C6).</param>
/// <remarks>It belongs to the app and not to a page. Make and use it on the thread of the user interface.</remarks>
public sealed class DriveChecksViewModel(IDriveChecker checker, TimeProvider time, Notifier notifier) : INotifyPropertyChanged
{
    private readonly Dictionary<Guid, DriveCheckViewModel> _lines = [];
    private bool _isReminding;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>For the log.</summary>
    public event Action<Exception>? Failed;

    /// <summary>The last check, and each other one that found something which is still there (SCR-HIST-01.E4).</summary>
    public IReadOnlyList<DriveCheckViewModel> Results { get; private set; } = [];

    public bool HasResults => Results.Count > 0;

    internal IDriveChecker Checker => checker;

    internal TimeProvider Time => time;

    /// <summary>Reads again when each was checked and what is damaged. It never fails.</summary>
    public async Task RefreshAsync()
    {
        try
        {
            var targets = await Task.Run(checker.Read);
            foreach (var gone in _lines.Where(l => !l.Value.IsWorking).Select(l => l.Key).Except(targets.Select(t => t.Id)).ToList())
            {
                _lines.Remove(gone);
            }

            foreach (var target in targets)
            {
                if (_lines.TryGetValue(target.Id, out var line))
                {
                    line.Apply(target);
                }
                else
                {
                    _lines[target.Id] = new DriveCheckViewModel(this, target);
                }
            }
        }
        catch (Exception e)
        {
            Fail(e); // what is shown stays
        }

        var known = _lines.Values.Where(l => l.HasResult).OrderByDescending(l => l.ResultUtc).ToList();
        IReadOnlyList<DriveCheckViewModel> results = [.. known.Where((l, i) => i == 0 || l.HasDamaged || l.IsWorking || l.Copied is not null)];
        if (!results.SequenceEqual(Results)) // or the keyboard would lose its place in the list
        {
            Results = results;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        }
    }

    /// <summary>Reminds of each drive once after 6 months (C6). It can be asked for as often as one likes, and never fails.</summary>
    public async Task RemindAsync()
    {
        // While one is checked the user need not be told; it is asked for again.
        if (_isReminding || _lines.Values.Any(l => l.IsWorking))
        {
            return;
        }

        _isReminding = true;
        try
        {
            foreach (var target in await Task.Run(checker.TakeReminders))
            {
                notifier.Tell(Notification.ForNotChecked(target.Id, target.Name));
            }
        }
        catch (Exception e)
        {
            Fail(e);
        }
        finally
        {
            _isReminding = false;
        }
    }

    /// <summary>For when the app closes: ends what is at work, and waits this long for the file that it is at.</summary>
    public void StopAndWait(TimeSpan limit)
    {
        var working = _lines.Values.Where(l => l.IsWorking).ToList();
        working.ForEach(l => l.Stop());
        var until = Environment.TickCount64 + (long)limit.TotalMilliseconds;
        working.ForEach(l => l.Wait(TimeSpan.FromMilliseconds(Math.Max(0, until - Environment.TickCount64))));
    }

    /// <summary>The check of a drive or network place, or null when nothing is backed up on it.</summary>
    public DriveCheckViewModel? Of(Guid id) => _lines.GetValueOrDefault(id);

    internal void Fail(Exception e) => Failed?.Invoke(e);
}
