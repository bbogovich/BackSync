using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A name on the user's own list of what is left out.</summary>
/// <param name="Meaning">Which files and folders it means, in words.</param>
/// <param name="RemoveName">What the button that takes it off the list is called for a screen reader.</param>
public sealed record LeftOutName(string Text, string Meaning, string RemoveName, ICommand RemoveCommand);

/// <summary>Settings (SCR-SET-01). A change applies at once; one that cannot be saved is taken back (I1).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly Scheduler _scheduler;
    private readonly RelayCommand _load;
    private readonly RelayCommand _about;
    private readonly RelayCommand _openStart;
    private readonly StartWithWindows? _start;

    // Those that are not saved yet, in their order: what is shown is what is saved with these changes made to it.
    private readonly List<Func<AppSettings, AppSettings>> _changes = [];
    private AppSettings _saved;
    private AppSettings _shown;

    /// <param name="load">Lets the user load a copy from a drive (DLG-SET-01), and returns when that is over.</param>
    /// <param name="about">Shows what BackSync is made of (DLG-SET-02).</param>
    /// <param name="start">Whether BackSync starts with Windows; without it that is not shown.</param>
    /// <param name="openStart">Opens the page of the settings of Windows with the apps that start.</param>
    public SettingsViewModel(
        Scheduler scheduler, Action? load = null, Action? about = null, StartWithWindows? start = null, Action? openStart = null)
    {
        _scheduler = scheduler;
        _saved = _shown = scheduler.Settings;
        KeepDays = DaysOf(_shown);
        Names = NamesOf(_shown);
        AddCommand = new RelayCommand(Add, () => true);
        _load = new RelayCommand(() => Load(load!), () => load is not null);
        _about = new RelayCommand(() => about!(), () => about is not null);
        _start = start;
        _openStart = new RelayCommand(() => openStart!(), () => openStart is not null);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool HasStart => _start is not null;

    /// <summary>Whether Windows starts BackSync, as it really is (E1).</summary>
    public bool StartsWithWindows
    {
        get => _start?.State == StartState.On;
        set
        {
            if (value != StartsWithWindows && CanChangeStart)
            {
                Switch(value);
            }
        }
    }

    /// <summary>What the user has switched off in Windows is switched on there and not here (R-RUN-001.C8).</summary>
    public bool CanChangeStart => _start is { CanChange: true, State: not StartState.OffInWindows };

    /// <summary>What Windows does at the next sign-in, and why it cannot be changed here if so.</summary>
    public string? StartAbout => _start switch
    {
        null => null,
        { State: StartState.OffInWindows } => Texts.StartOffInWindows,
        { State: StartState.Off, CanChange: false } => Texts.StartNotInstalled,
        { CanChange: false } => $"{AboutStart(_start)} {Texts.StartOnlyInstalled}",
        _ => AboutStart(_start),
    };

    /// <summary>The way to the settings of Windows, where they are what counts; otherwise null.</summary>
    public string? OpenStartText => _start?.State == StartState.OffInWindows ? Texts.StartOpenWindows : null;

    public ICommand OpenStartCommand => _openStart;

    /// <summary>Whether large copies wait while the battery is low (E4, R-RUN-001.C6).</summary>
    public bool IsEasyOnBattery
    {
        get => _shown.IsEasyOnBattery;
        set
        {
            if (value != IsEasyOnBattery)
            {
                Change(s => s with { IsEasyOnBattery = value });
            }
        }
    }

    /// <summary>For how long new tasks are suggested to keep removed files (E2).</summary>
    public Choices<int> KeepDays { get; private set; }

    public string? KeepWarning => _shown.KeepDays == 0 ? Texts.SetupKeepWarning : null;

    /// <summary>Whether files that programs, Windows and a Mac make for themselves are left out (E3).</summary>
    public bool LeavesOutTemporary
    {
        get => _shown.LeaveOut.Temporary;
        set
        {
            if (value != LeavesOutTemporary)
            {
                Change(s => s with { LeaveOut = s.LeaveOut with { Temporary = value } });
            }
        }
    }

    /// <summary>The names that the user leaves out (E3).</summary>
    public IReadOnlyList<LeftOutName> Names { get; private set; }

    public bool HasNames => Names.Count > 0;

    /// <summary>The name that is typed.</summary>
    public string NewName
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                (NameProblem, Note) = (null, null);
                Raise();
            }
        }
    } = "";

    /// <summary>Which files and folders the typed name would leave out; null when it cannot be used.</summary>
    public string? NewMeaning => _shown.LeaveOut.Check(NewName) is null ? MeaningOf(NewName.Trim()) : null;

    /// <summary>Why the typed name was not added, or null.</summary>
    public string? NameProblem { get; private set; }

    /// <summary>What happens now with files that were left out until now, or null.</summary>
    public string? Note { get; private set; }

    public ICommand AddCommand { get; }

    public ICommand LoadCommand => _load;

    public ICommand AboutCommand => _about;

    /// <summary>What went wrong with the last change, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The changes so far, until they are saved.</summary>
    public Task Saving { get; private set; } = Task.CompletedTask;

    /// <summary>Shows what Windows has now, because the user can change it there.</summary>
    public void LookAtStart()
    {
        _start?.Refresh();
        Raise();
    }

    private static string AboutStart(StartWithWindows start) => start.State switch
    {
        StartState.On => Texts.StartOn,
        StartState.Elsewhere => Texts.Format(Texts.StartElsewhere, start.Target!),
        StartState.Lost => Texts.Format(Texts.StartLost, start.Target!),
        _ => Texts.StartOff,
    };

    private void Switch(bool isOn)
    {
        (Problem, Note) = (null, null);
        try
        {
            _start!.Change(isOn);
        }
        catch (Exception)
        {
            Problem = Texts.NotSavedProblem.Text;
        }

        LookAtStart();
    }

    private static string MeaningOf(string name)
    {
        // Only a star at the ends can be said without explaining the signs.
        var core = name.Trim('*');
        var isPlain = core.Length > 0 && core.AsSpan().IndexOfAny('*', '?') < 0;
        return Texts.Format(
            (isPlain, name[0] == '*', name[^1] == '*') switch
            {
                (true, false, false) => Texts.SettingsNameIs,
                (true, true, false) => Texts.SettingsNameEnds,
                (true, false, true) => Texts.SettingsNameBegins,
                (true, true, true) => Texts.SettingsNameHas,
                _ => Texts.SettingsNameLike,
            },
            isPlain ? core : name);
    }

    private void Add()
    {
        var name = NewName.Trim();
        if (_shown.LeaveOut.Check(name) is { } problem)
        {
            NameProblem = (problem switch
            {
                LeaveOutProblem.Empty => Texts.SettingsNameEmptyProblem,
                LeaveOutProblem.HasFolder => Texts.SettingsNameFolderProblem,
                LeaveOutProblem.TooMuch => Texts.SettingsNameTooMuchProblem,
                LeaveOutProblem.Known => Texts.SettingsNameKnownProblem,
                LeaveOutProblem.TooMany => Texts.SettingsNamesFullProblem,
                _ => Texts.SettingsNameWrongProblem,
            }).With(name);
            Raise();
            return;
        }

        NewName = "";
        Change(s => s.LeaveOut.Check(name) is null ? s with { LeaveOut = s.LeaveOut.With(name) } : s);
    }

    private void Remove(string name)
    {
        Change(s => s with { LeaveOut = s.LeaveOut.Without(name) });
        Note = Texts.Format(Texts.SettingsNameBack, name);
        Raise();
    }

    private void Load(Action load)
    {
        load();
        _saved = _scheduler.Settings;
        Show();
    }

    private void Change(Func<AppSettings, AppSettings> change)
    {
        (Problem, Note) = (null, null);
        _changes.Add(change);
        Show();
        Saving = SaveAsync(Saving, change);
    }

    private async Task SaveAsync(Task before, Func<AppSettings, AppSettings> change)
    {
        await before;
        try
        {
            _saved = await Task.Run(() => _scheduler.Change(change));
        }
        catch (Exception)
        {
            (Problem, Note) = (Texts.NotSavedProblem.Text, null);
        }

        _changes.Remove(change);
        Show();
    }

    private void Show()
    {
        var before = _shown;
        _shown = _changes.Aggregate(_saved, (settings, change) => change(settings));
        if (_shown.KeepDays != KeepDays.Chosen!.Value)
        {
            KeepDays = DaysOf(_shown);
        }

        if (!_shown.LeaveOut.Equals(before.LeaveOut))
        {
            Names = NamesOf(_shown); // only then, because the rows and the focus in them are made anew
        }

        Raise();
    }

    private Choices<int> DaysOf(AppSettings settings)
    {
        Choices<int>? choices = null;
        return choices = DayChoices.Keep(
            () =>
            {
                if (choices is not null)
                {
                    Change(s => s with { KeepDays = choices.Chosen!.Value });
                }
            },
            settings.KeepDays);
    }

    private IReadOnlyList<LeftOutName> NamesOf(AppSettings settings) =>
    [
        .. settings.LeaveOut.Names.Select(n => new LeftOutName(
            n, MeaningOf(n), Texts.Format(Texts.SettingsNameRemoveOf, n), new RelayCommand(() => Remove(n), () => true))),
    ];

    private void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
}
