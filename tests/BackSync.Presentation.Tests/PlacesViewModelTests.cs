using System.Globalization;
using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-PLACE-01: what each card says.</summary>
public class PlacesViewModelTests
{
    private const long Terabyte = 1L << 40;
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private static readonly PlaceCard Usb = new(
        "Home drive", PlaceState.Present, null, ["Family photos", "Documents"])
    {
        Drive = new(Guid.NewGuid(), "Home drive", "BACKUP_A", "5A2C-91F4", "H", null, "NTFS", 2 * Terabyte),
        Room = new(Terabyte + (Terabyte / 2), 2 * Terabyte),
    };

    private static readonly PlaceCard Nas = new("backup", PlaceState.Present, null, ["Documents"]) { Address = @"\\nas\backup" };

    private static PlacesViewModel Model(Func<IReadOnlyList<PlaceCard>> read, Action<string>? signIn = null) =>
        new(read, signIn ?? (_ => { }), new FakeTime(Now));

    private static async Task<PlaceCardViewModel> Show(PlaceCard card)
    {
        var model = Model(() => [card]);
        await model.RefreshAsync();
        return Assert.Single(model.Cards);
    }

    /// <summary>E1 as in the mockup; A1: the serial number is read digit by digit.</summary>
    [Fact]
    public async Task ADriveShowsWhatIsOnItsLabel()
    {
        var card = await Show(Usb);

        Assert.Equal(("Home drive", Texts.PlaceConnected, true), (card.Name, card.StateText, card.IsConnected));
        Assert.Equal("Partition “BACKUP_A” · serial number 5A2C-91F4 · 1.5 TB free of 2 TB", card.Details);
        Assert.Equal("Partition “BACKUP_A” · serial number 5 A 2 C - 9 1 F 4 · 1.5 TB free of 2 TB", card.SpokenDetails);
        Assert.Equal("Used by: Family photos, Documents", card.UsedBy);
        Assert.Null(card.Explanation);
        Assert.False(card.CanSignIn);
    }

    /// <summary>S1. The year is said only when it is another one.</summary>
    [Fact]
    public async Task ADriveThatIsAwaySaysSinceWhen()
    {
        var away = Usb with { State = PlaceState.Away, Room = null, LastSeenUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc) };
        var november = new DateTime(2026, 11, 3).ToString("d MMMM", CultureInfo.CurrentCulture);

        var card = await Show(away);
        Assert.Equal(($"Away since {november}", false), (card.StateText, card.IsConnected));
        Assert.Equal("Partition “BACKUP_A” · serial number 5A2C-91F4", card.Details);
        Assert.Contains("2025", (await Show(away with { LastSeenUtc = new(2025, 11, 3, 8, 0, 0, DateTimeKind.Utc) })).StateText, StringComparison.Ordinal);
        Assert.Equal(Texts.PlaceAway, (await Show(away with { LastSeenUtc = null })).StateText);
    }

    [Fact]
    public async Task AnOffSiteDriveSaysSoAndADriveWithoutATaskToo()
    {
        var card = await Show(Usb with { Drive = Usb.Drive! with { OffSite = true }, UsedBy = [] });

        Assert.Contains(Texts.PlaceOffSite, card.Details, StringComparison.Ordinal);
        Assert.Equal(Texts.PlaceUnused, card.UsedBy);
    }

    /// <summary>E2, and R-PLC-003.C5, C6 (S2 to S4): the reasons are told apart.</summary>
    [Fact]
    public async Task EachReasonIsToldApart()
    {
        Assert.Equal((@"\\nas\backup", Texts.PlaceConnected), ((await Show(Nas)).Details, (await Show(Nas)).StateText));
        Assert.Equal(Texts.PlaceLocked, (await Show(Usb with { State = PlaceState.Locked })).Explanation);
        Assert.Equal(Texts.PlaceUnsure, (await Show(Usb with { State = PlaceState.Unsure })).Explanation);

        var signIn = await Show(Nas with { State = PlaceState.SignInNeeded });
        Assert.Equal((Texts.PlaceSignIn, true), (signIn.Explanation, signIn.CanSignIn));
        var blocked = await Show(Nas with { State = PlaceState.Blocked });
        Assert.Equal((Texts.PlaceBlocked, false), (blocked.Explanation, blocked.CanSignIn));
        Assert.All([signIn, blocked], c => Assert.Equal((Texts.PlaceAway, false), (c.StateText, c.IsConnected)));
    }

    [Fact]
    public async Task TheSignInIsOpenedForTheAddressOfTheCard()
    {
        var signedIn = new TaskCompletionSource<string>();
        var model = Model(() => [Nas with { State = PlaceState.SignInNeeded }], signedIn.SetResult);
        await model.RefreshAsync();

        model.Cards[0].SignInCommand.Execute(null);

        Assert.Equal(@"\\nas\backup", await signedIn.Task.WaitAsync(TimeSpan.FromSeconds(30)));
    }

    /// <summary>Without a card, and when they cannot be read, the window says so.</summary>
    [Fact]
    public async Task NothingToShowIsExplained()
    {
        var model = Model(() => []);
        Assert.Null(model.Message); // it has not been read yet
        await model.RefreshAsync();
        Assert.Equal(Texts.PlacesNone, model.Message);

        var broken = Model(() => throw new InvalidOperationException());
        await broken.RefreshAsync();
        Assert.Equal((Texts.PlacesProblem, 0), (broken.Message, broken.Cards.Count));
    }
}
