using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>After how many days without an update the user is reminded of one destination.</summary>
public sealed record ReminderChoice(string Text, Guid Link, Choices<int> Days);

/// <summary>What can be changed of a task (SCR-TASK-01.E7, E1). Nothing applies before it is saved.</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class TaskChangeViewModel : INotifyPropertyChanged
{
    private readonly SyncTask _before;
    private readonly Func<Func<SyncTask, SyncTask>, Task> _change;
    private readonly RelayCommand _save;
    private bool _isSaving;

    /// <param name="change">Changes the task and shows it.</param>
    /// <param name="folders">What each destination is called, by its link.</param>
    /// <param name="isRename">Whether only the name was asked for, so that it gets the focus.</param>
    internal TaskChangeViewModel(
        SyncTask task, IReadOnlyDictionary<Guid, string> folders, bool isRename, Func<Func<SyncTask, SyncTask>, Task> change, Action close)
    {
        (_before, _change, IsRename) = (task, change, isRename);
        _save = new RelayCommand(() => _ = SaveAsync(), () => !_isSaving && Name.Trim().Length > 0);
        CancelCommand = new RelayCommand(close, () => true);
        Name = task.Name;
        Modes = new(
            null,
            (TaskMode.Automatic, Texts.SetupAutomatic, Texts.SetupAutomaticAbout),
            (TaskMode.OnRequest, Texts.SetupOnRequest, Texts.SetupOnRequestAbout));
        Modes.Choose(task.Mode);
        HasTimes = task.Purpose != TaskPurpose.Checkpoint;
        KeepDays = Days(SetupViewModel.KeptDays, task.KeepDays, d => TaskTexts.Kept(d, Texts.SetupDays, Texts.SetupKeepNot));
        Reminders =
        [
            .. task.Links.Select(l => new ReminderChoice(
                Texts.Format(Texts.SetupRemindOf, $"“{folders.GetValueOrDefault(l.Id, task.Name)}”"), l.Id,
                Days(SetupFolder.RemindDays, l.RemindDays, d => Texts.Format(Texts.SetupDays, d)))),
        ];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsRename { get; }

    public string Name
    {
        get;
        set
        {
            field = value;
            Show();
        }
    }

    /// <summary>Whether there is more to change than the name: a checkpoint is saved on request, and keeps nothing aside.</summary>
    public bool HasTimes { get; }

    public Choices<TaskMode> Modes { get; }

    public IReadOnlyList<ReminderChoice> Reminders { get; }

    public Choices<int> KeepDays { get; }

    /// <summary>What a shorter time does to files that are kept now (R-CPY-002.C4, C9), or null.</summary>
    public string? KeepWarning => KeepDays?.Chosen?.Value switch
    {
        null => null,
        0 => Texts.SetupKeepWarning,
        { } days when days < _before.KeepDays => Texts.Format(Texts.ChangeKeepShorter, days),
        _ => null,
    };

    /// <summary>Why it could not be saved, or null.</summary>
    public string? Problem { get; private set; }

    public ICommand SaveCommand => _save;

    public ICommand CancelCommand { get; }

    public async Task SaveAsync()
    {
        if (!_save.CanExecute(null))
        {
            return;
        }

        (_isSaving, Problem) = (true, null);
        Show();
        try
        {
            var (name, mode, keep, days) = (
                Name.Trim(), Modes.Chosen!.Value, KeepDays.Chosen!.Value, Reminders.ToDictionary(r => r.Link, r => r.Days.Chosen!.Value));
            await _change(task => task with
            {
                Name = name,
                Mode = mode,
                KeepDays = keep,
                Links = [.. task.Links.Select(l => l with { RemindDays = days.GetValueOrDefault(l.Id, l.RemindDays) })],
            });
        }
        catch (Exception)
        {
            Problem = Texts.NotSavedProblem.Text;
        }
        finally
        {
            _isSaving = false;
            Show();
        }
    }

    // A number that is not offered stays possible as long as it is the one in use.
    private Choices<int> Days(IEnumerable<int> offered, int now, Func<int, string> text)
    {
        var days = offered.Contains(now) ? offered : [now, .. offered];
        Choices<int> choices = new(Show, days.Select(d => (d, text(d), (string?)null)));
        choices.Choose(now);
        return choices;
    }

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _save.RaiseCanExecuteChanged();
    }
}
