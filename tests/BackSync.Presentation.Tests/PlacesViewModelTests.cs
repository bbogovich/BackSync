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
        new(read, signIn ?? (_ => { }), new FakeTime(Now), new Notifier(new FakeTime(Now)));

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
        Assert.Equal(Texts.PlaceLocked.With("Home drive"), (await Show(Usb with { State = PlaceState.Locked })).Explanation);
        Assert.Equal(Texts.PlaceUnsure.With("Home drive"), (await Show(Usb with { State = PlaceState.Unsure })).Explanation);

        var signIn = await Show(Nas with { State = PlaceState.SignInNeeded });
        Assert.Equal((Texts.PlaceSignIn.With("backup"), true), (signIn.Explanation, signIn.CanSignIn));
        var blocked = await Show(Nas with { State = PlaceState.Blocked });
        Assert.Equal((Texts.PlaceBlocked.With("backup"), false), (blocked.Explanation, blocked.CanSignIn));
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
        Assert.Equal((Texts.PlacesProblem.With(), 0), (broken.Message, broken.Cards.Count));
    }

    /// <summary>R-PLC-004.TC-1 (C3): the message follows the confirmation of Windows, and not the click.</summary>
    [Fact]
    public async Task ThatADriveCanBeUnpluggedIsSaidWhenWindowsHasConfirmedIt()
    {
        var notifier = new Notifier(new FakeTime(Now));
        var card = Usb;
        var answer = new TaskCompletionSource<UnplugResult>();
        var asked = new List<Guid>();
        var model = new PlacesViewModel(() => [card, Nas], _ => { }, new FakeTime(Now), notifier, id =>
        {
            asked.Add(id);
            return answer.Task.Result;
        });
        var told = new List<Notification>();
        notifier.Due += (_, e) => told.Add(e);
        await model.RefreshAsync();
        Assert.Equal([true, false], model.Cards.Select(c => c.CanUnplug));

        var unplugging = model.UnplugAsync(card.Drive!.Id);
        Assert.Equal((Texts.PlaceConnected, Texts.PlaceReleasing, false), (model.Cards[0].StateText, model.Cards[0].Explanation, model.Cards[0].CanUnplug));
        await model.RefreshAsync(); // it is still being released after another look
        await model.UnplugAsync(card.Drive!.Id); // a second click does nothing
        Assert.Equal(Texts.PlaceReleasing, model.Cards[0].Explanation);
        Assert.Empty(told);

        card = Usb with { State = PlaceState.Released, Room = null };
        answer.SetResult(UnplugResult.Released);
        await unplugging;

        Assert.Equal([card.Drive!.Id], asked);
        Assert.Equal(new Notification(NotificationKind.CanBeUnplugged, "Home drive", Texts.UnplugDone, card.Drive!.Id), Assert.Single(told));
        Assert.Equal((Texts.PlaceReleased, null, false, false),
            (model.Cards[0].StateText, model.Cards[0].Explanation, model.Cards[0].IsConnected, model.Cards[0].CanUnplug));
    }

    /// <summary>R-PLC-004.TC-1 (C3): a refused drive is in use by another program, and that is no notification (UXR-GEN-004.C1).</summary>
    [Fact]
    public async Task ARefusedDriveIsUsedByAnotherProgram()
    {
        var notifier = new Notifier(new FakeTime(Now));
        var card = Usb;
        var result = UnplugResult.InUse;
        var model = new PlacesViewModel(() => [card], _ => { }, new FakeTime(Now), notifier, _ => result);
        var (told, refused) = (0, 0);
        notifier.Due += (_, _) => told++;
        model.Refused += (_, _) => refused++;
        await model.RefreshAsync();

        await model.UnplugAsync(card.Drive!.Id);
        Assert.Equal((0, 1), (told, refused));
        Assert.Equal((Texts.PlaceConnected, Texts.PlaceInUse.With("Home drive"), true), (model.Cards[0].StateText, model.Cards[0].Explanation, model.Cards[0].CanUnplug));

        // BackSync itself is told apart from another program.
        result = UnplugResult.InUseByBackSync;
        await model.UnplugAsync(card.Drive!.Id);
        Assert.Equal((0, 2, Texts.PlaceInUseByBackSync.With("Home drive")), (told, refused, model.Cards[0].Explanation));

        // It is not said any more when the drive has been away.
        card = Usb with { State = PlaceState.Away };
        await model.RefreshAsync();
        card = Usb;
        await model.RefreshAsync();
        Assert.Null(model.Cards[0].Explanation);

        // One that is away already needs no message.
        result = UnplugResult.NotConnected;
        await model.UnplugAsync(card.Drive!.Id);
        Assert.Equal((0, 2), (told, refused));
    }

    /// <summary>An error is no confirmation.</summary>
    [Fact]
    public async Task AnErrorWhileUnpluggingIsNotTakenForARelease()
    {
        var notifier = new Notifier(new FakeTime(Now));
        var model = new PlacesViewModel(() => [Usb], _ => { }, new FakeTime(Now), notifier, _ => throw new IOException());
        var told = 0;
        notifier.Due += (_, _) => told++;
        await model.RefreshAsync();

        await model.UnplugAsync(Usb.Drive!.Id);

        Assert.Equal((0, Texts.PlaceInUseByBackSync.With("Home drive")), (told, model.Cards[0].Explanation));
    }
}
