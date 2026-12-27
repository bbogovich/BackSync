using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The state behind "Drives and places" (SCR-PLACE-01).</summary>
/// <param name="read">Reads what there is to show, on another thread.</param>
/// <param name="signIn">Opens the sign-in of Windows for an address, on another thread.</param>
/// <param name="notifier">Told when Windows has confirmed that a drive can be unplugged (R-PLC-004.C3).</param>
/// <param name="unplug">Has Windows let go of a drive, on another thread. Without it, no drive can be unplugged here.</param>
/// <param name="checks">The check of each drive (E4). Without it, none can be checked here.</param>
public sealed class PlacesViewModel(
    Func<IReadOnlyList<PlaceCard>> read, Action<string> signIn, TimeProvider time, Notifier notifier,
    Func<Guid, UnplugResult>? unplug = null, DriveChecksViewModel? checks = null)
    : INotifyPropertyChanged
{
    // Drives that are being let go, and why others could not be let go since they were connected.
    private readonly HashSet<Guid> _releasing = [];
    private readonly Dictionary<Guid, ProblemText> _inUse = [];
    private IReadOnlyList<PlaceCard> _read = [];
    private int _reads;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>A drive could not be let go; its card says so.</summary>
    public event EventHandler? Refused;

    public IReadOnlyList<PlaceCardViewModel> Cards { get; private set; } = [];

    /// <summary>What a check does and what it cannot tell; null when there is nothing to check.</summary>
    public string? CheckNote => Cards.Any(c => c.Check is not null) ? Texts.CheckNote : null;

    /// <summary>Why there is no card, or null.</summary>
    public string? Message { get; private set; }

    /// <summary>Reads everything again. Call it on the thread that shows it; the read that began last counts.</summary>
    public async Task RefreshAsync()
    {
        var number = ++_reads;
        IReadOnlyList<PlaceCard>? cards;
        try
        {
            cards = await Task.Run(read);
            await (checks?.RefreshAsync() ?? Task.CompletedTask);
        }
        catch (Exception)
        {
            cards = null; // said in the window
        }

        if (number == _reads)
        {
            _read = cards ?? [];
            foreach (var gone in _inUse.Keys.Except(_read.Where(c => c.State == PlaceState.Present).Select(c => c.Drive?.Id).OfType<Guid>()))
            {
                _inUse.Remove(gone);
            }

            Message = cards is null ? Texts.PlacesProblem.With() : cards.Count == 0 ? Texts.PlacesNone : null;
            Show();
        }
    }

    /// <summary>Has a drive let go, and tells what came of it. Call it on the thread that shows it.</summary>
    public async Task UnplugAsync(Guid driveId)
    {
        if (unplug is null || !_releasing.Add(driveId))
        {
            return;
        }

        _inUse.Remove(driveId);
        Show();
        UnplugResult result;
        try
        {
            result = await Task.Run(() => unplug(driveId));
        }
        catch (Exception)
        {
            result = UnplugResult.InUseByBackSync; // without a confirmation it must not be unplugged
        }

        _releasing.Remove(driveId);
        if (result is UnplugResult.InUse or UnplugResult.InUseByBackSync)
        {
            _inUse[driveId] = result == UnplugResult.InUse ? Texts.PlaceInUse : Texts.PlaceInUseByBackSync;
        }

        await RefreshAsync();
        if (result == UnplugResult.Released)
        {
            var name = _read.FirstOrDefault(c => c.Drive?.Id == driveId)?.Name ?? Texts.AppName;
            notifier.Tell(Notification.ForUnplugged(driveId, name));
        }
        else if (result != UnplugResult.NotConnected)
        {
            Refused?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Show()
    {
        Cards = [.. _read.Select(Describe)];
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
    }

    private PlaceCardViewModel Describe(PlaceCard card)
    {
        var check = (card.Drive?.Id ?? card.NetworkId) is { } place ? checks?.Of(place) : null;
        if (unplug is null || card is not { Drive.Id: var id, State: PlaceState.Present })
        {
            return new PlaceCardViewModel(card, signIn, time) { Check = check };
        }

        var isReleasing = _releasing.Contains(id);
        return new PlaceCardViewModel(card, signIn, time, isReleasing ? null : () => _ = UnplugAsync(id))
        {
            HasUnplug = true, Check = check,
            Explanation = isReleasing ? Texts.PlaceReleasing : _inUse.TryGetValue(id, out var why) ? why.With(card.Name) : null,
        };
    }
}

/// <summary>What one card says.</summary>
public sealed class PlaceCardViewModel
{
    internal PlaceCardViewModel(PlaceCard card, Action<string> signIn, TimeProvider time, Action? unplug = null)
    {
        Name = card.Name;
        IsConnected = card.State == PlaceState.Present;
        StateText = IsConnected ? Texts.PlaceConnected
            : card.State == PlaceState.Released ? Texts.PlaceReleased
            : AwayText(card.LastSeenUtc, time);
        Explanation = (card.State switch
        {
            PlaceState.Locked => Texts.PlaceLocked,
            PlaceState.SignInNeeded => Texts.PlaceSignIn,
            PlaceState.Blocked => Texts.PlaceBlocked,
            PlaceState.Unsure => Texts.PlaceUnsure,
            _ => null,
        })?.With(card.Name);
        Details = DetailsOf(card, isSpoken: false);
        SpokenDetails = DetailsOf(card, isSpoken: true);
        UsedBy = card.UsedBy.Count == 0 ? Texts.PlaceUnused : Texts.Format(Texts.PlaceUsedBy, string.Join(", ", card.UsedBy));
        CanSignIn = card is { State: PlaceState.SignInNeeded, Address: not null };
        SignInCommand = new RelayCommand(() => _ = Task.Run(() => signIn(card.Address!)), () => CanSignIn);
        CanUnplug = unplug is not null;
        UnplugCommand = new RelayCommand(() => unplug?.Invoke(), () => CanUnplug);
        UnplugText = Texts.Format(Texts.UnplugDrive, card.Name);
    }

    public string Name { get; }

    public bool IsConnected { get; }

    public string StateText { get; }

    /// <summary>Why it cannot be used although it may be connected, and what to do; otherwise null.</summary>
    public string? Explanation { get; internal init; }

    public string Details { get; }

    /// <summary>The same for screen readers, which would read a serial number as words (A1).</summary>
    public string SpokenDetails { get; }

    public string UsedBy { get; }

    public bool CanSignIn { get; }

    public ICommand SignInCommand { get; }

    /// <summary>It is a connected drive, so it has the button "Unplug" (E3), also while that cannot be clicked.</summary>
    public bool HasUnplug { get; internal init; }

    public bool CanUnplug { get; }

    public ICommand UnplugCommand { get; }

    /// <summary>The button with the name of the drive, for the menu and for screen readers.</summary>
    public string UnplugText { get; }

    /// <summary>The check of what is on it (E4); null when nothing is backed up there.</summary>
    public DriveCheckViewModel? Check { get; internal init; }

    /// <summary>What is not there cannot be read, but it says when that was done last.</summary>
    public bool CanCheck => IsConnected && Check is not null;

    /// <summary>The card as one sentence, for screen readers.</summary>
    public string Announcement => $"{Name}, {StateText}";

    internal static string AwayText(DateTime? sinceUtc, TimeProvider time)
    {
        if (sinceUtc is not { } utc)
        {
            return Texts.PlaceAway;
        }

        var since = TimeZoneInfo.ConvertTimeFromUtc(utc, time.LocalTimeZone);
        var isThisYear = since.Year == time.GetLocalNow().Year;
        return Texts.Format(isThisYear ? Texts.PlaceAwaySince : Texts.PlaceAwaySinceYear, since);
    }

    private static string DetailsOf(PlaceCard card, bool isSpoken)
    {
        if (card.Drive is not { } drive)
        {
            return card.Address ?? "";
        }

        var serial = isSpoken ? string.Join(' ', drive.PartitionSerial.AsEnumerable()) : drive.PartitionSerial;
        var text = Texts.Format(Texts.PlacePartition, drive.PartitionName, serial);
        if (card.Room is { } room)
        {
            text += " · " + Texts.Format(Texts.PlaceRoom, SizeText.Of(room.Free, isAvailable: true), SizeText.Of(room.Size));
        }

        return drive.OffSite ? $"{text} · {Texts.PlaceOffSite}" : text;
    }
}
