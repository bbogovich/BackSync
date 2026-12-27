using System.Globalization;
using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-PLACE-01.E4, SCR-HIST-01.E4: the check of a drive (R-HLT-003).</summary>
public class DriveChecksViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Home = Guid.NewGuid();
    private static readonly DamagedCopy Photo = new(Guid.NewGuid(), "Photos", null, "", "2025/a.jpg", DamageReason.Different);
    private static readonly DamagedCopy Kept = new(
        Guid.NewGuid(), "Letters", new DateTime(2026, 3, 1, 9, 30, 0, DateTimeKind.Utc), "Letters 2026-03-01", "b.txt", DamageReason.Missing);

    private readonly FakeChecker _checker = new();
    private readonly List<Notification> _told = [];
    private readonly DriveChecksViewModel _checks;

    public DriveChecksViewModelTests()
    {
        var notifier = new Notifier(new FakeTime(Now));
        notifier.Due += (_, n) => _told.Add(n);
        _checks = new DriveChecksViewModel(_checker, new FakeTime(Now), notifier);
    }

    private static string Day(DateTime day, string format = "d MMMM") => day.ToString(format, CultureInfo.CurrentCulture);

    private static string Fill(string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, text, values);

    private static DateTime Utc(int month, int day, int year = 2026) => new(year, month, day, 12, 0, 0, DateTimeKind.Utc);

    private static CheckDone Done(DateTime start, DateTime end, int files = 10, int damaged = 0, int unjudged = 0) =>
        new(start, end, files, files * 1000, damaged, unjudged);

    private void Set(DriveCheck? state = null, params DamagedCopy[] damaged) =>
        _checker.Targets = [new CheckTarget(Home, "Home drive", state ?? new DriveCheck(Home), damaged)];

    private async Task<DriveCheckViewModel> Open(DriveCheck? state = null, params DamagedCopy[] damaged)
    {
        Set(state, damaged);
        await _checks.RefreshAsync();
        return _checks.Of(Home)!;
    }

    /// <summary>C2: the date of the last complete check; both dates when it was spread over days.</summary>
    [Fact]
    public async Task ItSaysWhenEverythingWasReadLast()
    {
        var line = await Open();
        Assert.Equal((Texts.CheckNever, Texts.CheckDrive, false), (line.LastText, line.ButtonText, line.HasResult));
        Assert.Equal("Check this drive: Home drive", line.ButtonName);

        await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2)) });
        Assert.Equal($"Last checked {Day(Utc(10, 2))}", line.LastText);
        await Open(new(Home) { Last = Done(Utc(10, 2, 2025), Utc(10, 2, 2025)) });
        Assert.Contains("2025", line.LastText, StringComparison.Ordinal);
        await Open(new(Home) { Last = Done(Utc(9, 20), Utc(10, 2)) });
        Assert.Equal($"Last checked from {Day(Utc(9, 20), "d MMMM yyyy")} to {Day(Utc(10, 2), "d MMMM yyyy")}", line.LastText);
        Assert.Same(line, _checks.Of(Home)); // a card that shows it need not change
    }

    /// <summary>C4: one that was stopped says how far it is, and does not pass for a complete one.</summary>
    [Fact]
    public async Task AStoppedCheckCanGoOn()
    {
        var line = await Open(new(Home) { StartedUtc = Utc(12, 20), Files = 4, Unjudged = 1, TotalFiles = 9 });

        Assert.Equal((Texts.CheckGoOn, Texts.CheckNever, false), (line.ButtonText, line.LastText, line.HasResult));
        Assert.Equal($"The check of {Day(Utc(12, 20))} is not complete: 5 of 9 files are done", line.Begun);
    }

    /// <summary>C2, C4: progress while it reads, "Stop", and the result.</summary>
    [Fact]
    public async Task ItShowsHowFarItIsAndCanBeStopped()
    {
        var line = await Open();
        List<string?> progress = [];
        line.PropertyChanged += (_, _) => progress.Add(line.Progress);
        _checker.OnCheck = (report, stop) =>
        {
            report(new(0, 0, 0, 0, true));
            report(new(3, 2048, 10, 4096, false));
            Assert.True(line.IsWorking);
            Assert.Equal(Texts.CheckStop, line.ButtonText);
            Assert.False(line.CanCopy);
            line.CheckCommand.Execute(null);
            Assert.True(stop.IsCancellationRequested);
            Assert.False(line.CheckCommand.CanExecute(null));
            Set(new(Home) { StartedUtc = Utc(12, 26), Files = 3, TotalFiles = 10 });
            return CheckOutcome.Stopped;
        };

        line.CheckCommand.Execute(null);
        await line.Working;

        Assert.Contains(Texts.CheckWaiting, progress);
        Assert.Contains($"Reading: 3 of 10 files, 2 KB of 4 KB", progress);
        Assert.Equal((false, null, null, Texts.CheckGoOn), (line.IsWorking, line.Progress, line.Problem, line.ButtonText));
        Assert.True(line.CheckCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(CheckOutcome.Away)]
    [InlineData(CheckOutcome.LetGo)]
    [InlineData(null)]
    public async Task WhyItEndedEarlyIsTold(CheckOutcome? outcome)
    {
        var line = await Open();
        List<Exception> failures = [];
        _checks.Failed += failures.Add;
        _checker.OnCheck = (_, _) => outcome ?? throw new InvalidOperationException();

        line.CheckCommand.Execute(null);
        await line.Working;

        var text = outcome switch
        {
            CheckOutcome.Away => Texts.CheckEndedAway, CheckOutcome.LetGo => Texts.CheckEndedLetGo, _ => Texts.CheckEndedFailed,
        };
        Assert.Equal(text.With("Home drive"), line.Problem);
        Assert.Equal(outcome is null ? 1 : 0, failures.Count);
        Assert.False(line.IsWorking);
    }

    /// <summary>C3 and the screen: "41,870 files read, all fine", or what is damaged; what was not compared is no secret.</summary>
    [Fact]
    public async Task TheResultIsANumberOrAList()
    {
        var line = await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2), 41870) });
        Assert.Equal($"Home drive was checked on {Day(Utc(10, 2), "d MMMM yyyy")}", line.ResultTitle);
        Assert.Equal($"{41870:N0} files read, all fine.", line.ResultText);
        Assert.False(line.HasDamaged || line.HasCopy);

        await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2), unjudged: 2) });
        Assert.Equal($"10 files read, all fine. {Fill(Texts.CheckUnjudgedMany, 2)}", line.ResultText);

        await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2), damaged: 2) }, Photo, Kept);
        Assert.Equal("10 files checked. 2 are damaged or missing.", line.ResultText);
        Assert.Equal([@"2025\a.jpg", "b.txt"], line.Damaged.Select(d => d.File));
        Assert.Equal("Backup “Photos”", line.Damaged[0].Where);
        Assert.StartsWith("Checkpoint of ", line.Damaged[1].Where, StringComparison.Ordinal);
        Assert.Equal([Texts.DamageDifferent, Texts.DamageMissing], line.Damaged.Select(d => d.Why));
        Assert.Equal((true, true, Texts.CheckOnlyNamed), (line.HasCopy, line.CanCopy, line.OnlyNamed));

        await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2), damaged: 1) }, Kept);
        Assert.False(line.HasCopy || line.CanCopy); // C5: files of a checkpoint are only named

        await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2), damaged: 1) });
        Assert.Equal(Fill(Texts.CheckRepaired, 10), line.ResultText); // not "all fine": that was not read
    }

    /// <summary>What a check that is not complete has found is told, and not as the result of the one before.</summary>
    [Fact]
    public async Task DamageIsToldBeforeTheCheckIsComplete()
    {
        var line = await Open(
            new(Home) { StartedUtc = Utc(12, 20), Files = 4, TotalFiles = 9, Last = Done(Utc(1, 2), Utc(1, 2)) }, Photo);

        Assert.Equal(Fill(Texts.CheckTitleBegun, "Home drive"), line.ResultTitle);
        Assert.Equal("4 files checked. 1 is damaged or missing.", line.ResultText);
        Assert.Equal([line], _checks.Results);
    }

    [Fact]
    public async Task CopyingAgainTellsWhatItDidAndWhy()
    {
        var line = await Open(new(Home) { Last = Done(Utc(10, 2), Utc(10, 2), damaged: 1) }, Photo);
        _checker.OnCopy = () => new(CheckOutcome.Complete, 2,
        [
            new("gone.jpg", RestoreReason.NotInCopy), new("new.jpg", RestoreReason.ChangedSince),
            new("bad.jpg", RestoreReason.Damaged), new("open.jpg", RestoreReason.InUse),
        ]);

        line.CopyCommand.Execute(null);
        await line.Working;

        Assert.Equal($"{Fill(Texts.CheckCopiedMany, 2)} {Fill(Texts.CheckLeftMany, 4)}", line.Copied);
        Assert.Equal(
            [Texts.CheckLeftNoOriginal, Texts.CheckLeftChanged, Texts.CheckLeftOriginal, Texts.LeftInUse], line.Left.Select(l => l.Why));
        Assert.Null(line.Problem);

        _checker.OnCopy = () => new(CheckOutcome.Away, 0, []);
        line.CopyCommand.Execute(null);
        await line.Working;
        Assert.Equal((Texts.CheckCopiedNone, Texts.CheckCopyAway.With("Home drive")), (line.Copied, line.Problem));

        _checker.OnCopy = () => new(CheckOutcome.Complete, 0, []);
        line.CopyCommand.Execute(null);
        await line.Working;
        Assert.Equal((Texts.CheckCopiedRight, null), (line.Copied, line.Problem));
    }

    /// <summary>The history shows the last check, and others only as long as something is damaged there.</summary>
    [Fact]
    public async Task ResultsAreTheLastCheckAndAllDamage()
    {
        CheckTarget Target(string name, int day, params DamagedCopy[] damaged)
        {
            var id = Guid.NewGuid();
            return new CheckTarget(id, name, new DriveCheck(id) { Last = Done(Utc(10, day), Utc(10, day)) }, damaged) { IsNetwork = name == "NAS" };
        }

        _checker.Targets = [Target("Old", 1), Target("Bad", 2, Photo), Target("NAS", 3), new(Home, "Never", new DriveCheck(Home), [])];
        await _checks.RefreshAsync();

        Assert.Equal(["NAS", "Bad"], _checks.Results.Select(r => r.ResultTitle.Split(' ')[0]));
        Assert.Equal(Texts.CheckPlace, _checks.Results[0].ButtonText);
        var before = _checks.Results;
        await _checks.RefreshAsync();
        Assert.Same(before, _checks.Results);
    }

    /// <summary>C6: whom the checker names is told; nobody is asked for while a check runs.</summary>
    [Fact]
    public async Task TheReminderNamesTheDrive()
    {
        var line = await Open();
        _checker.Reminders = _checker.Targets;
        _checker.OnCheck = (_, stop) =>
        {
            _checks.RemindAsync().Wait(stop);
            return CheckOutcome.Complete;
        };
        line.CheckCommand.Execute(null);
        await line.Working;
        Assert.Empty(_told);

        await _checks.RemindAsync();
        var told = Assert.Single(_told);
        Assert.Equal((NotificationKind.NotChecked, "Home drive needs a check", Home), (told.Kind, told.Title, told.About));
    }

    [Fact]
    public async Task ClosingStopsTheCheck()
    {
        var line = await Open();
        using var begun = new ManualResetEventSlim();
        _checker.OnCheck = (_, stop) =>
        {
            begun.Set();
            stop.WaitHandle.WaitOne();
            return CheckOutcome.Stopped;
        };
        line.CheckCommand.Execute(null);
        begun.Wait();

        _checks.StopAndWait(TimeSpan.FromSeconds(30));
        await line.Working;
        Assert.False(line.IsWorking);
    }

    /// <summary>SCR-PLACE-01.E4: only what is connected and has copies can be checked; the date is told always.</summary>
    [Fact]
    public async Task ACardHasTheCheckOfItsDrive()
    {
        Set();
        var drive = new Drive(Home, "Home drive", "BACKUP_A", "5A2C-91F4", "H", null, "NTFS", 1000);
        PlaceCard[] cards =
        [
            new("Home drive", PlaceState.Present, null, []) { Drive = drive },
            new("Home drive", PlaceState.Away, null, []) { Drive = drive },
            new("nas", PlaceState.Present, null, []) { NetworkId = Guid.NewGuid() },
        ];
        var places = new PlacesViewModel(() => cards, _ => { }, new FakeTime(Now), new Notifier(new FakeTime(Now)), checks: _checks);

        await places.RefreshAsync();

        Assert.Equal([true, false, false], places.Cards.Select(c => c.CanCheck));
        Assert.Same(places.Cards[0].Check, places.Cards[1].Check);
        Assert.Null(places.Cards[2].Check);
        Assert.Equal(Texts.CheckNote, places.CheckNote);
    }

    private sealed class FakeChecker : IDriveChecker
    {
        public IReadOnlyList<CheckTarget> Targets { get; set; } = [];

        public IReadOnlyList<CheckTarget> Reminders { get; set; } = [];

        public Func<Action<CheckProgress>, CancellationToken, CheckOutcome> OnCheck { get; set; } = (_, _) => CheckOutcome.Complete;

        public Func<RepairResult> OnCopy { get; set; } = () => new(CheckOutcome.Complete, 0, []);

        public IReadOnlyList<CheckTarget> Read() => Targets;

        public IReadOnlyList<CheckTarget> TakeReminders() => Reminders;

        public CheckOutcome Check(Guid target, Action<CheckProgress>? progress, CancellationToken cancellationToken) =>
            OnCheck(progress!, cancellationToken);

        public RepairResult CopyAgain(Guid target, Action<RestoreProgress>? progress, CancellationToken cancellationToken) => OnCopy();
    }
}
