using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A folder of a task that is being set up, with what was found out about it (DLG-SETUP-02).</summary>
public sealed class SetupFolder : INotifyPropertyChanged
{
    internal static readonly int[] RemindDays = [7, 14, 30, 45, 90];
    private readonly Action _changed;
    private readonly RelayCommand _nameDrive;
    private string _path = "";
    private string? _place;
    private bool _isNew;
    private bool _isLooking;
    private bool _isRemindChosen;
    private bool _isSettingReminder;

    internal SetupFolder(string label, Action changed, Action<SetupFolder> remove, Func<SetupFolder, Task> nameDrive)
    {
        (Label, _changed) = (label, changed);
        RemoveCommand = new RelayCommand(() => remove(this), () => true);
        _nameDrive = new RelayCommand(() => _ = nameDrive(this), () => NeedsName);
        Reminders = new(
            () => _isRemindChosen |= !_isSettingReminder,
            RemindDays.Select(d => (d, Texts.Format(Texts.SetupDays, d), (string?)null)));
        SuggestReminder(false);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Label { get; }

    /// <summary>What the button that chooses it is called for a screen reader.</summary>
    public string ChooseText => Texts.Format(Texts.SetupChooseFor, Label);

    /// <summary>The folder as the user typed or chose it, or the one that BackSync took on a whole drive.</summary>
    public string Path
    {
        get => _path;
        set
        {
            var path = value.Trim();
            if (path != _path)
            {
                (_path, _isNew, Drive, _isRemindChosen) = (path, false, null, false);
                _changed();
            }
        }
    }

    /// <summary>Where it is, or null as long as that is not known.</summary>
    public string? PlaceText => !IsReady ? null
        : _place is null ? Texts.SetupOnComputer
        : Texts.Format(Texts.SetupOnPlace, _place);

    public string? NewText => _isNew && IsReady ? Texts.SetupNewFolder : null;

    /// <summary>Why it cannot be used, or null.</summary>
    public string? Error { get; private set; }

    public string? RoomText { get; private set; }

    /// <summary>What the user should know although the folder can be used.</summary>
    public string? Warning { get; private set; }

    /// <summary>Whether its drive has to be named before it can be used.</summary>
    public bool NeedsName => Unnamed is not null;

    /// <summary>Only what was added can be taken away.</summary>
    public bool CanRemove { get; internal init; }

    public ICommand RemoveCommand { get; }

    public ICommand NameDriveCommand => _nameDrive;

    /// <summary>After how many days without an update the user is reminded.</summary>
    public Choices<int> Reminders { get; }

    public string RemindText => Texts.Format(Texts.SetupRemindOf, FriendlyName);

    /// <summary>The folder and its place by their names.</summary>
    public string FriendlyName => _place is null ? $"“{LeafName}”" : Texts.Format(Texts.SetupFolderOn, LeafName, _place);

    internal string PlaceName => _place ?? LeafName;

    internal string LeafName => _path.TrimEnd('\\', '/') is var path && path.LastIndexOfAny(['\\', '/']) is >= 0 and var at && at < path.Length - 1
        ? path[(at + 1)..] : _path;

    internal bool IsReady => _path.Length > 0 && !_isLooking && Error is null;

    internal NewDrive? Drive { get; private set; }

    /// <summary>The drive that the user has not named yet.</summary>
    internal Partition? Unnamed { get; private set; }

    internal SetupMeasure? Measure { get; private set; }

    internal ChosenFolder Chosen => new(_path, _isNew, Drive) { RemindDays = Reminders.Chosen!.Value };

    /// <summary>Takes over what was chosen under another label, before anything looks at it.</summary>
    internal SetupFolder With(ChosenFolder chosen)
    {
        (_path, _isNew, Drive) = (chosen.Path, chosen.IsNew, chosen.Drive);
        return this;
    }

    internal void BeginLook()
    {
        (_isLooking, Error, RoomText, Warning, Unnamed, Measure) = (_path.Length > 0, null, null, null, null, null);
        Show();
    }

    internal void Take(SetupFinding found)
    {
        (_isLooking, _path, _isNew, Drive) = (false, found.Folder.Path, found.Folder.IsNew, found.Folder.Drive);
        (_place, Unnamed, Error, Measure) = (found.Place, found.Unnamed, found.Error, found.Measure);
        if (found.Measure is { } measure)
        {
            RoomText = measure.Free is { } free
                ? Texts.Format(Texts.SetupRoom, SizeText.Of(measure.Needed), SizeText.Of(free, isAvailable: true))
                : Texts.Format(Texts.SetupRoomUnknown, SizeText.Of(measure.Needed));
        }

        if (!_isRemindChosen)
        {
            SuggestReminder(found.IsOffSite);
        }

        Show();
    }

    internal void Refuse(string error)
    {
        Error = error;
        Show();
    }

    internal void Warn(string? warning)
    {
        Warning = warning;
        Show();
    }

    private void SuggestReminder(bool isOffSite)
    {
        _isSettingReminder = true;
        Reminders.Choose(TaskSetup.RemindDaysFor(isOffSite));
        _isSettingReminder = false;
    }

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _nameDrive.RaiseCanExecuteChanged();
    }
}

/// <summary>What was found out about a chosen folder.</summary>
/// <param name="Folder">The folder itself, or the one to take instead on a whole drive.</param>
/// <param name="Place">The drive or network computer by its name; null when it is on this computer.</param>
/// <param name="Unnamed">Its drive, when the user has to name it first.</param>
internal sealed record SetupFinding(
    ChosenFolder Folder, string? Place = null, bool IsOffSite = false, Partition? Unnamed = null, string? Error = null, SetupMeasure? Measure = null);
