using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The state behind "Drives and places" (SCR-PLACE-01).</summary>
/// <param name="read">Reads what there is to show, on another thread.</param>
/// <param name="signIn">Opens the sign-in of Windows for an address, on another thread.</param>
public sealed class PlacesViewModel(Func<IReadOnlyList<PlaceCard>> read, Action<string> signIn, TimeProvider time)
    : INotifyPropertyChanged
{
    private int _reads;

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<PlaceCardViewModel> Cards { get; private set; } = [];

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
        }
        catch (Exception)
        {
            cards = null; // said in the window
        }

        if (number == _reads)
        {
            Cards = [.. (cards ?? []).Select(c => new PlaceCardViewModel(c, signIn, time))];
            Message = cards is null ? Texts.PlacesProblem : cards.Count == 0 ? Texts.PlacesNone : null;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        }
    }
}

/// <summary>What one card says.</summary>
public sealed class PlaceCardViewModel
{
    internal PlaceCardViewModel(PlaceCard card, Action<string> signIn, TimeProvider time)
    {
        Name = card.Name;
        IsConnected = card.State == PlaceState.Present;
        StateText = IsConnected ? Texts.PlaceConnected : AwayText(card.LastSeenUtc, time);
        Explanation = card.State switch
        {
            PlaceState.Locked => Texts.PlaceLocked,
            PlaceState.SignInNeeded => Texts.PlaceSignIn,
            PlaceState.Blocked => Texts.PlaceBlocked,
            PlaceState.Unsure => Texts.PlaceUnsure,
            _ => null,
        };
        Details = DetailsOf(card, isSpoken: false);
        SpokenDetails = DetailsOf(card, isSpoken: true);
        UsedBy = card.UsedBy.Count == 0 ? Texts.PlaceUnused : Format(Texts.PlaceUsedBy, string.Join(", ", card.UsedBy));
        CanSignIn = card is { State: PlaceState.SignInNeeded, Address: not null };
        SignInCommand = new RelayCommand(() => _ = Task.Run(() => signIn(card.Address!)), () => CanSignIn);
    }

    public string Name { get; }

    public bool IsConnected { get; }

    public string StateText { get; }

    /// <summary>Why it cannot be used although it may be connected, and what to do; otherwise null.</summary>
    public string? Explanation { get; }

    public string Details { get; }

    /// <summary>The same for screen readers, which would read a serial number as words (A1).</summary>
    public string SpokenDetails { get; }

    public string UsedBy { get; }

    public bool CanSignIn { get; }

    public ICommand SignInCommand { get; }

    /// <summary>The card as one sentence, for screen readers.</summary>
    public string Announcement => $"{Name}, {StateText}";

    private static string AwayText(DateTime? sinceUtc, TimeProvider time)
    {
        if (sinceUtc is not { } utc)
        {
            return Texts.PlaceAway;
        }

        var since = TimeZoneInfo.ConvertTimeFromUtc(utc, time.LocalTimeZone);
        var isThisYear = since.Year == time.GetLocalNow().Year;
        return Format(isThisYear ? Texts.PlaceAwaySince : Texts.PlaceAwaySinceYear, since);
    }

    private static string DetailsOf(PlaceCard card, bool isSpoken)
    {
        if (card.Drive is not { } drive)
        {
            return card.Address ?? "";
        }

        var serial = isSpoken ? string.Join(' ', drive.PartitionSerial.AsEnumerable()) : drive.PartitionSerial;
        var text = Format(Texts.PlacePartition, drive.PartitionName, serial);
        if (card.Room is { } room)
        {
            text += " · " + Format(Texts.PlaceRoom, SizeText.Of(room.Free, isAvailable: true), SizeText.Of(room.Size));
        }

        return drive.OffSite ? $"{text} · {Texts.PlaceOffSite}" : text;
    }

    private static string Format(string text, params object[] values) =>
        string.Format(CultureInfo.CurrentCulture, text, values);
}
