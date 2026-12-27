using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>R-UI-002.C3, C4: the notifications themselves, whatever they are about.</summary>
public sealed class NotifierTests : IDisposable
{
    private static readonly CardSetup Backup = new("Photos", TaskPurpose.Backup, 30);
    private readonly FakeTime _time = new(new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero));
    private readonly List<Notification> _told = [];
    private readonly List<Notification> _opened = [];
    private readonly Notifier _notifier;

    public NotifierTests()
    {
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null); // what is told later is then told at once
        _notifier = new Notifier(_time);
        SynchronizationContext.SetSynchronizationContext(context);
        _notifier.Due += (_, e) => _told.Add(e);
        _notifier.Opened += (_, e) => _opened.Add(e);
    }

    public void Dispose() => _notifier.Dispose();

    private static Notification About(string title) => new(NotificationKind.LateOrProblem, title, "text", title);

    /// <summary>C4: Windows shows one at a time, so a click is about the one that was told last.</summary>
    [Fact]
    public void AClickOpensTheOneThatIsShown()
    {
        _notifier.Click(); // nothing was told yet
        _notifier.Tell(About("one"));
        _notifier.Tell(About("two"));
        _notifier.Click();
        Assert.Equal(["one"], _told.Select(t => t.Title));

        _time.Advance(Notifier.Apart);
        _notifier.Click();

        Assert.Equal(["one", "two"], _told.Select(t => t.Title));
        Assert.Equal(["one", "two"], _opened.Select(t => t.Title));
        _time.Advance(Notifier.Apart);
        _notifier.Tell(About("three"));
        Assert.Equal(3, _told.Count);
    }

    /// <summary>UXR-GEN-004.C2: once a day for the same, and at once for something new.</summary>
    [Fact]
    public void TheSameIsToldOnceADay()
    {
        _notifier.Tell(About("one"), "a");
        _notifier.Tell(About("again"), "a");
        _time.Advance(TimeSpan.FromHours(23));
        _notifier.Tell(About("again"), "a");
        _notifier.Tell(About("new"), "a", "b");
        _time.Advance(TimeSpan.FromHours(23));
        _notifier.Tell(About("again"), "b");
        _time.Advance(TimeSpan.FromHours(1));
        _notifier.Tell(About("next day"), "a");

        Assert.Equal(["one", "new", "next day"], _told.Select(t => t.Title));
    }

    /// <summary>What Windows can hold: a title of 63 characters and a text of 255.</summary>
    [Fact]
    public void LongNamesAreShortened()
    {
        var file = @"C:\" + new string('x', 400) + "Budget.xlsx";

        _notifier.Tell(Notification.ForQuestions([new SyncQuestion(QuestionKind.TwoVersions, file, null, null)], [], Backup, "")!);
        _notifier.Tell(Notification.ForProblem(Guid.Empty, file, Backup));
        _time.Advance(Notifier.Apart);

        Assert.All(_told, t => Assert.InRange(t.Title.Length, 1, 63));
        Assert.All(_told, t => Assert.InRange(t.Text.Length, 1, 255));
        Assert.Contains("Budget.xlsx", _told[0].Title, StringComparison.Ordinal);
        Assert.Contains("Budget.xlsx”", _told[1].Text, StringComparison.Ordinal);
        Assert.EndsWith(".", _told[1].Text, StringComparison.Ordinal);
    }

    /// <summary>C3, C4: what BackSync asks about drives while no window is open; a click opens the first question.</summary>
    [Fact]
    public void QuestionsAboutDrivesAreToldTogether()
    {
        var drive = new Drive(Guid.NewGuid(), "Home drive", "HOME", "5A2C-91F4", "H", null, "NTFS", 4, true);
        var found = new Partition(@"F:\", "BACKUP", "77B1-0C3E", null, null, "NTFS", 4);
        var unsure = new DriveQuestion(DriveQuestionKind.Unsure, drive, [found], drive.Id, false, false, false);
        var twins = unsure with { Kind = DriveQuestionKind.Twins };

        var one = Notification.ForDrives([unsure])!;
        var two = Notification.ForDrives([twins, unsure])!;

        Assert.Null(Notification.ForDrives([]));
        Assert.Equal((NotificationKind.Question, "Is this Home drive?", unsure), (one.Kind, one.Title, one.About));
        Assert.Contains("“Home drive”", one.Text, StringComparison.Ordinal);
        Assert.Contains("2 questions", two.Title, StringComparison.Ordinal);
        Assert.Same(twins, two.About);
    }
}
