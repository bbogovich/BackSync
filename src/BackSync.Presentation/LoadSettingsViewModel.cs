using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A folder of the settings that are to be loaded, and where it is on this computer.</summary>
public sealed class LoadedFolderRow : INotifyPropertyChanged
{
    private readonly LoadedFolder _folder;

    internal LoadedFolderRow(LoadedFolder folder, Func<string, string?> choose, Action changed)
    {
        _folder = folder;
        TasksText = Texts.Format(Texts.LoadFolderTasks, LoadSettingsViewModel.Quoted(folder.Tasks));
        ChooseCommand = new RelayCommand(
            () =>
            {
                if (choose(ChooseText) is { } chosen)
                {
                    (Chosen, Problem) = (chosen, null);
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
                    changed();
                }
            },
            () => true);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Where it was on the other computer.</summary>
    public string Address => _folder.Address;

    public string TasksText { get; }

    /// <summary>What the button is called for a screen reader, and the window to choose in.</summary>
    public string ChooseText => Texts.Format(Texts.SetupChooseFor, Address);

    public ICommand ChooseCommand { get; }

    /// <summary>Where it was found, what the user chose, or that it is missing.</summary>
    public string State => Chosen is { } chosen ? Texts.Format(Texts.LoadFolderChosen, chosen)
        : _folder.FoundAt is { } found ? Texts.Format(Texts.LoadFolderFound, found)
        : _folder.IsLookedForLater ? Texts.LoadFolderNetwork
        : Texts.LoadFolderMissing;

    /// <summary>Why the chosen folder cannot be used, or null.</summary>
    public string? Problem { get; private set; }

    internal Guid Id => _folder.Id;

    internal string? Chosen { get; private set; }

    internal bool IsMissing => Chosen is null && _folder is { FoundAt: null, IsLookedForLater: false };

    internal void Refuse(PlaceRefusal refusal)
    {
        Problem = FolderFinder.TextOf(new FolderRefusal(refusal), Chosen!);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Problem)));
    }
}

/// <summary>Loads the settings of another computer from a drive (DLG-SET-01).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class LoadSettingsViewModel : INotifyPropertyChanged
{
    private readonly SettingsLoader _loader;
    private readonly Func<string, string?> _choose;
    private readonly Action<IReadOnlyList<SyncTask>> _loaded;
    private readonly TimeProvider _time;
    private readonly RelayCommand _lookAgain;
    private readonly RelayCommand _load;
    private SettingsPlan? _plan;
    private int _asked;

    /// <param name="choose">Lets the user choose a folder in a window with this title; null when that is cancelled.</param>
    /// <param name="loaded">
    /// Told which tasks are new or have other folders now. It is told of none when loading failed, although some may be stored.
    /// </param>
    public LoadSettingsViewModel(
        SettingsLoader loader, Func<string, string?> choose, Action<IReadOnlyList<SyncTask>> loaded, TimeProvider? time = null)
    {
        (_loader, _choose, _loaded, _time) = (loader, choose, loaded, time ?? TimeProvider.System);
        _lookAgain = new RelayCommand(() => Working = LookAsync(), () => !IsWorking);
        _load = new RelayCommand(
            () => Working = LoadAsync(_plan!),
            () => !IsWorking && !IsDone && _plan is { } plan && (plan.New.Count > 0 || Folders.Any(f => f.Chosen is not null)));
        Working = LookAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What it does now, or null.</summary>
    public string? Progress { get; private set; }

    public bool IsWorking => Progress is not null;

    /// <summary>The last thing that was begun, until it is over.</summary>
    public Task Working { get; private set; }

    /// <summary>The copies that can be loaded (E1).</summary>
    public Choices<SettingsOffer>? Offers { get; private set; }

    public bool HasOffers => Offers is { Items.Count: > 0 } && !IsDone;

    /// <summary>Copies that were found and cannot be loaded, with the reason (S2).</summary>
    public IReadOnlyList<string> Unusable { get; private set; } = [];

    /// <summary>That there is nothing to load (S1), or null.</summary>
    public string? Note { get; private set; }

    public ICommand LookAgainCommand => _lookAgain;

    /// <summary>Whether it is shown what loading would bring.</summary>
    public bool HasPlan => _plan is not null && !IsDone;

    /// <summary>The tasks that would be new here (E2), or null.</summary>
    public string? TasksText => _plan is { New.Count: > 0 } ? Texts.Format(Texts.LoadTasks, Quoted(_plan.New)) : null;

    public string? KnownText => _plan is { Known.Count: > 0 } ? Texts.Format(Texts.LoadKnown, Quoted(_plan.Known)) : null;

    /// <summary>The folders of these tasks (E3).</summary>
    public IReadOnlyList<LoadedFolderRow> Folders { get; private set; } = [];

    public bool HasFolders => Folders.Count > 0 && !IsDone;

    /// <summary>What becomes of the names that the other computer leaves out, or null.</summary>
    public string? NamesText => _plan switch
    {
        { BringsRules: true, Names: { Count: > 0 } names } => Texts.Format(Texts.LoadNamesTaken, string.Join(", ", names)),
        { OtherNames: { Count: > 0 } others } => Texts.Format(Texts.LoadNamesOther, string.Join(", ", others)),
        _ => null,
    };

    /// <summary>What the user has to know before two computers do the same, or null.</summary>
    public string? Warning => _plan is { New.Count: > 0 } && Offers?.Chosen is { Value.IsOwn: false } ? Texts.LoadTwice : null;

    public ICommand LoadCommand => _load;

    public string? Problem { get; private set; }

    /// <summary>It was loaded (S4); <see cref="Results"/> says what came of it.</summary>
    public bool IsDone { get; private set; }

    public IReadOnlyList<string> Results { get; private set; } = [];

    internal static string Quoted(IEnumerable<string> names) => string.Join(", ", names.Select(n => $"“{n}”"));

    private async Task LookAsync()
    {
        (_plan, Folders, Offers, Unusable, Note, Problem) = (null, [], null, [], null, null);
        Show(Texts.LoadLooking);
        IReadOnlyList<SettingsOffer> found = [];
        try
        {
            found = await Task.Run(_loader.Find);
        }
        catch (Exception)
        {
            // Like a drive without a copy: the user can only connect it again and look once more.
        }

        Unusable = [.. found.Where(o => o.Problem is not null).Select(o =>
            Texts.Format(o.Problem == SettingsProblem.Newer ? Texts.LoadNewer : Texts.LoadDamaged, o.Drive))];
        var usable = found.Where(o => o.Problem is null).ToList();
        Note = found.Count == 0 ? Texts.LoadNone : null;
        Offers = new(() => Working = PlanAsync(Offers!.Chosen!.Value), usable.Select(o => (o, TextOf(o), (string?)Texts.Format(Texts.LoadOn, o.Drive))));
        Show(null);
        if (usable.Count == 1)
        {
            Offers.Choose(usable[0]);
            await Working;
        }
    }

    private async Task PlanAsync(SettingsOffer offer)
    {
        // Another copy may be chosen meanwhile; only what was asked last is shown.
        var asked = ++_asked;
        (_plan, Folders, Note, Problem) = (null, [], null, null);
        Show(Texts.LoadReading);
        try
        {
            var plan = await Task.Run(() => _loader.Plan(offer));
            if (asked != _asked)
            {
                return;
            }

            _plan = plan;
            Folders = [.. plan.Folders.Select(f => new LoadedFolderRow(f, _choose, () => Show(Progress)))];
            Note = plan.New.Count == 0 ? Texts.LoadNothingNew : null;
        }
        catch (Exception)
        {
            if (asked != _asked)
            {
                return;
            }

            Problem = Texts.LoadFailedProblem.Text;
        }

        Show(null);
    }

    private async Task LoadAsync(SettingsPlan plan)
    {
        var shown = Folders.Where(f => f.Chosen is not null).ToDictionary(f => f.Id, f => f.Chosen!);
        Problem = null;
        Show(Texts.LoadLoading);
        try
        {
            var load = await Task.Run(() => _loader.Load(plan, shown));
            if (load is { RefusedFolder: { } refused, Refusal: { } refusal })
            {
                Folders.First(f => f.Id == refused).Refuse(refusal);
            }
            else
            {
                IsDone = true;
                Results = [.. ResultsOf(load)];
                _loaded(load.Loaded);
            }
        }
        catch (Exception)
        {
            Problem = Texts.LoadFailedProblem.Text;
            _loaded([]);
        }

        Show(null);
    }

    private IEnumerable<string> ResultsOf(SettingsLoad load)
    {
        if (load.Loaded.Count > 0)
        {
            yield return Texts.Format(Texts.LoadedTasks, Quoted(load.Loaded.Select(t => t.Name)));
            if (Folders.Any(f => f.IsMissing))
            {
                yield return Texts.LoadedWaits;
            }
        }

        foreach (var (task, refusal) in load.NotLoaded)
        {
            yield return refusal.Task is { } other
                ? Texts.Format(Texts.LoadUsedBy, task, other) : Texts.Format(Texts.LoadNotTogether, task);
        }
    }

    private string TextOf(SettingsOffer offer)
    {
        var written = TimeZoneInfo.ConvertTimeFromUtc(offer.WrittenUtc, _time.LocalTimeZone);
        return offer.IsOwn ? Texts.Format(Texts.LoadOfferOwn, written) : Texts.Format(Texts.LoadOffer, offer.Computer, written);
    }

    private void Show(string? progress)
    {
        Progress = progress;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _lookAgain.RaiseCanExecuteChanged();
        _load.RaiseCanExecuteChanged();
    }
}
