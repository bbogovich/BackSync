using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

public partial class TaskCardTests
{
    internal static readonly RunResult Clean = new(RunOutcome.Complete, 2, 0, []);

    internal static readonly DateTimeOffset Now = new(2026, 12, 26, 14, 14, 0, TimeSpan.Zero);

    /// <summary>A run to one destination.</summary>
    internal delegate RunResult OneRun(IProgress<RunProgress> progress, CancellationToken cancel);

    /// <summary>A model on a backup to one destination that keeps the facts as the real one does.</summary>
    private static TaskCard Model(
        OneRun run, BackupFacts? backup = null, TimeProvider? time = null,
        Action<IReadOnlyList<SetAsideFile>>? makeRoom = null, Action<HeldChanges>? agree = null,
        Action<string>? signIn = null, Action<LargeChange>? agreeLarge = null, Func<LargeChange, RunResult>? putBack = null)
    {
        time ??= new FakeTime(Now);
        backup ??= new BackupFacts(time);
        return WithoutContext(() => new TaskCard(
            backup.Record(run), look => [backup.Read(look)], "/original", "/backup", time, _ => backup.Reminded(),
            makeRoom is null ? null : (_, files) => makeRoom(files), agree is null ? null : (_, held) => agree(held), signIn,
            large: new((_, change) => agreeLarge?.Invoke(change), (_, change, _) => putBack?.Invoke(change) ?? Clean)));
    }

    private readonly Dictionary<TaskCard, HomeViewModel> _homes = [];

    /// <summary>The window that shows only this card: what needs the user is told there.</summary>
    private HomeViewModel HomeOf(TaskCard card, string? notice = null)
    {
        if (!_homes.TryGetValue(card, out var home))
        {
            _homes[card] = home = WithoutContext(() => new HomeViewModel([card], null, notice, card.Notifier, null, _ => { }));
        }

        return home;
    }

    /// <summary>The test's own context would show changes later, on another thread; without one they are shown at once.</summary>
    internal static T WithoutContext<T>(Func<T> make)
    {
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            return make();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(context);
        }
    }

    /// <summary>R-HLT-001.TC-2: a backup that never ran says so, with what to do.</summary>
    [Fact]
    public void BeforeTheFirstRunThereIsNoBackupYet()
    {
        using var model = Model((_, _) => Clean);

        Assert.Equal((LinkStatus.NoBackupYet, Texts.StatusNoBackupYet), (model.Status, model.StatusText));
        Assert.True(model.UpdateCommand.CanExecute(null));
        Assert.Contains("Update now", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Null(HomeOf(model).Notice);
    }

    /// <summary>R-HLT-001.V1, TC-2 (C5): all runs disabled, a green backup turns late, then to a problem, by itself.</summary>
    [Fact]
    public async Task AGreenBackupTurnsLateByTheClockAlone()
    {
        var time = new FakeTime(Now);
        using var model = Model((_, _) => Clean, new BackupFacts(time), time);
        await model.UpdateAsync();
        Assert.Equal((LinkStatus.UpToDate, Texts.HomeTitleAllWell), (model.Status, HomeOf(model).Title));
        model.Start();

        time.Advance(TimeSpan.FromDays(7));
        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.Contains("2026", model.StatusText, StringComparison.Ordinal); // no longer the time alone
        time.Advance(TimeSpan.FromHours(1));
        Assert.Equal(LinkStatus.Late, model.Status);
        Assert.StartsWith(Texts.StatusLate, model.StatusText, StringComparison.Ordinal);
        Assert.Contains("7 days", HomeOf(model).Notice, StringComparison.Ordinal);
        Assert.Equal(Texts.HomeTitle, HomeOf(model).Title);

        time.Advance(TimeSpan.FromDays(7));
        Assert.Equal((LinkStatus.Problem, LinkStatus.Problem), (model.Status, model.Overall));
        Assert.Contains("14 days", HomeOf(model).Notice, StringComparison.Ordinal);

        await model.UpdateAsync();
        Assert.Equal((LinkStatus.UpToDate, null), (model.Status, HomeOf(model).Notice));
    }

    /// <summary>R-HLT-001.TC-3 (C6): late for 3 days is 3 notifications, each with folder, drive, age and next step.</summary>
    [Fact]
    public void ALateBackupIsNotifiedOnceADay()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        backup.Facts = backup.Facts with { LastSuccessUtc = Now.UtcDateTime.AddDays(-7), LastRun = backup.Ended(RunOutcome.Complete) };
        List<Notification> told = [];
        using (var model = Model((_, _) => Clean, backup, time))
        {
            model.Notifier.Due += (_, e) => told.Add(e);
            model.Start();
            time.Advance(TimeSpan.FromHours(30));
        }

        Assert.Equal(2, told.Count);

        // A restart does not tell it again on the same day.
        backup.Facts = backup.Facts with { Away = [new("/backup")] };
        using var again = Model((_, _) => Clean, backup, time);
        again.Notifier.Due += (_, e) => told.Add(e);
        again.Start();
        time.Advance(TimeSpan.FromHours(42));

        Assert.Equal(3, told.Count);
        Assert.All(told, t => Assert.Equal((NotificationKind.LateOrProblem, Texts.ReminderTitle), (t.Kind, t.Title)));
        Assert.All(told, t => Assert.Contains("“/original”", t.Text, StringComparison.Ordinal));
        Assert.All(told, t => Assert.Contains("“/backup”", t.Text, StringComparison.Ordinal));
        Assert.All(told, t => Assert.Contains("Update now", t.Text, StringComparison.Ordinal));
        Assert.Equal(["7 days", "8 days", "9 days"], told.Select(t => t.Text.Split("” ")[2][..6]));
        Assert.Contains("connect it", told[2].Text, StringComparison.Ordinal);
    }

    /// <summary>A notification of Windows holds 255 characters; the next step is its end and must not be cut off.</summary>
    [Fact]
    public void LongFolderNamesLeaveRoomForTheNextStep()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        backup.Facts = backup.Facts with { CreatedUtc = Now.UtcDateTime.AddDays(-400), Away = [new("a"), new("b")] };
        var (original, copy) = (@"C:\" + new string('x', 300) + "Photos", @"E:\" + new string('y', 300) + "Copies");
        Notification? told = null;
        using var model = WithoutContext(() => new TaskCard(
            backup.Record((_, _) => Clean), look => [backup.Read(look) with { Folder = copy }], original, copy, time,
            _ => backup.Reminded()));
        model.Notifier.Due += (_, e) => told = e;

        model.Start();
        time.Advance(TimeSpan.Zero);

        Assert.InRange(told!.Text.Length, 200, 255);
        Assert.Contains("Photos”", told.Text, StringComparison.Ordinal);
        Assert.Contains(@"“E:\", told.Text, StringComparison.Ordinal);
        Assert.EndsWith("Update now.", told.Text, StringComparison.Ordinal);
        Assert.Contains(original, HomeOf(model).Notice, StringComparison.Ordinal);
    }

    /// <summary>R-HLT-001.C5: waking up looks at once, and finds a folder that left.</summary>
    [Fact]
    public async Task RefreshLooksAtOnce()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        using var model = Model((_, _) => Clean, backup, time);
        await model.UpdateAsync();
        model.Start();
        time.Advance(TimeSpan.Zero);

        backup.Leaves = [new("/backup")];
        model.Refresh();
        time.Advance(TimeSpan.Zero);

        Assert.Equal(LinkStatus.Away, model.Status);
        Assert.Contains("/backup", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>R-HLT-001.C5: a folder that never answers does not stop the clock.</summary>
    [Fact]
    public async Task ALookThatHangsDoesNotStopTheClock()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        using var model = Model((_, _) => Clean, backup, time);
        await model.UpdateAsync();
        using var looking = new ManualResetEventSlim();
        using var answer = new ManualResetEventSlim();
        List<Notification> told = [];
        model.Notifier.Due += (_, e) => told.Add(e);
        backup.Looking = () =>
        {
            looking.Set();
            answer.Wait();
        };
        model.Start();
        var hanging = Task.Run(() => time.Advance(TimeSpan.Zero));
        looking.Wait();

        time.Advance(TimeSpan.FromDays(7) + TimeSpan.FromHours(1));

        Assert.Equal(LinkStatus.Late, model.Status);
        Assert.Single(told);
        answer.Set();
        await hanging;
    }

    /// <summary>R-HLT-001.C1: after a restart the stored end of the last run is shown, with what to do.</summary>
    [Theory]
    [InlineData(RunOutcome.Stopped, LinkStatus.Problem, "stopped before")]
    [InlineData(RunOutcome.Failed, LinkStatus.Problem, "could not be finished")]
    [InlineData(RunOutcome.Held, LinkStatus.NeedsYou, "Nothing has been changed")]
    [InlineData(RunOutcome.CompleteWithSkips, LinkStatus.UpToDateExcept, "left some items")]
    public void AfterARestartTheLastRunIsExplained(RunOutcome outcome, LinkStatus status, string message)
    {
        var backup = new BackupFacts(new FakeTime(Now));
        backup.Facts = backup.Facts with { LastSuccessUtc = Now.UtcDateTime.AddDays(-1), LastRun = backup.Ended(outcome) };
        using var model = Model((_, _) => Clean, backup);

        Assert.Equal(status, model.Status);
        Assert.Contains(message, model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("Update now", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Null(model.Backups[0].AnswerText);
    }

    /// <summary>ST-1.V1: a run does not hide that the backup is late; its progress is shown beside the status.</summary>
    [Fact]
    public async Task ALateBackupStaysLateWhileItIsUpdated()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        backup.Facts = backup.Facts with { LastSuccessUtc = Now.UtcDateTime.AddDays(-8), LastRun = backup.Ended(RunOutcome.Complete) };
        (LinkStatus Status, string? Progress) during = default;
        TaskCard? shown = null;
        using var model = Model(
            (progress, _) =>
            {
                progress.Report(new RunProgress(1, 4));
                during = (shown!.Status, shown.ProgressText);
                return Clean;
            },
            backup, time);
        shown = model;

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.Late, during.Status);
        Assert.Contains("1", during.Progress, StringComparison.Ordinal);
        Assert.Equal((LinkStatus.UpToDate, null), (model.Status, model.ProgressText));
    }

    /// <summary>A-HLT-1: what cannot be read is never shown as up to date.</summary>
    [Fact]
    public async Task FactsThatCannotBeReadAreAProblem()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        using var model = Model((_, _) => Clean, backup, time);
        await model.UpdateAsync();

        backup.Looking = () => throw new IOException("0x80070005");
        model.Start();
        time.Advance(TimeSpan.Zero);

        Assert.Equal(LinkStatus.Problem, model.Status);
        Assert.DoesNotContain("0x80070005", model.Backups[0].Message, StringComparison.Ordinal);
        backup.Looking = null;
        time.Advance(TimeSpan.FromHours(1));
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    [Fact]
    public async Task ACompleteRunIsUpToDateWithTheTime()
    {
        using var model = Model((_, _) => Clean);

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.StartsWith(Texts.StatusUpToDate, model.StatusText, StringComparison.Ordinal);
        Assert.Contains("14", model.StatusText, StringComparison.Ordinal);
        Assert.Equal(Texts.HomeTitleAllWell, HomeOf(model).Title);
    }

    [Fact]
    public async Task SkippedFilesAreCountedAndExplained()
    {
        using var model = Model((_, _) => new(RunOutcome.CompleteWithSkips, 1, 0,
            [new("Budget.xlsx", SkipReason.CopyFailed), new("b", SkipReason.Link)]));

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.UpToDateExcept, model.Status);
        Assert.Contains("2", model.StatusText, StringComparison.Ordinal);
        Assert.Contains("Budget.xlsx", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("online only", model.Backups[0].Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMissingOriginalNamesTheFolder()
    {
        using var model = Model((_, _) => new(RunOutcome.Failed, 0, 0, []));

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.Problem, model.Status);
        Assert.Contains("/original", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>R-PLC-003.C5, C6: each reason has its own message, and names the folder.</summary>
    [Fact]
    public void EachReasonHasItsOwnMessage()
    {
        PlaceState[] reasons =
            [PlaceState.Away, PlaceState.Locked, PlaceState.SignInNeeded, PlaceState.Blocked, PlaceState.Unsure, PlaceState.Released];
        var messages = reasons.Select(reason =>
        {
            var backup = Succeeded();
            backup.Facts = backup.Facts with { Away = [new("/backup", reason)] };
            using var model = Model((_, _) => Clean, backup);
            Assert.Null(model.Backups[0].AnswerText);
            return model.Backups[0].Message!;
        }).ToList();

        Assert.Equal(reasons.Length, messages.Distinct().Count());
        Assert.All(messages, m => Assert.Contains("/backup", m, StringComparison.Ordinal));
    }

    [Fact]
    public void TwoReasonsAreBothTold()
    {
        var backup = Succeeded();
        backup.Facts = backup.Facts with { Away = [new("/original", PlaceState.Locked), new("/backup")] };
        using var model = Model((_, _) => Clean, backup);

        Assert.Contains("“/original” is locked", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("“/backup” is away", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>SCR-PLACE-01.S3 on Home: the sign-in of Windows is opened, and the backup runs after it.</summary>
    [Fact]
    public async Task ARefusedSignInOffersTheSignInOfWindows()
    {
        var backup = Succeeded();
        backup.Facts = backup.Facts with { Away = [new("/original"), new("/backup", PlaceState.SignInNeeded)] };
        List<string> done = [];
        using var model = Model(
            (_, _) =>
            {
                done.Add("run");
                return Clean;
            },
            backup, signIn: done.Add);

        Assert.Equal(Texts.SignInButton, model.Backups[0].AnswerText);
        await model.Backups[0].AnswerAsync();

        Assert.Equal(["/backup", "run"], done);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    /// <summary>R-PLC-003: a folder that comes back is shown without a look and without a run.</summary>
    [Fact]
    public void WhatWasNoticedIsShown()
    {
        var backup = Succeeded();
        using var model = Model((_, _) => Clean, backup);
        backup.Looking = () => Assert.Fail("The watcher has looked already.");

        backup.Facts = backup.Facts with { Away = [new("/backup")] };
        model.ReadAgain();
        Assert.Equal(LinkStatus.Away, model.Status);

        backup.Facts = backup.Facts with { Away = [] };
        model.ReadAgain();
        Assert.Equal((LinkStatus.UpToDate, null), (model.Status, model.Backups[0].Message));
    }

    /// <summary>R-PLC-001.V1: a place that is away is named, with what to do; it is no problem of the backup.</summary>
    [Fact]
    public async Task AFolderThatIsAwayIsNamed()
    {
        var run = new RunResult(RunOutcome.NotStarted, 0, 0, []);
        using var one = Model((_, _) => run with { Away = [new("/backup")] }, Succeeded());
        using var both = Model((_, _) => run with { Away = [new("/original"), new("/backup")] }, Succeeded());

        await one.UpdateAsync();
        await both.UpdateAsync();

        Assert.Equal(LinkStatus.Away, one.Status);
        Assert.StartsWith(Texts.StatusAway, one.StatusText, StringComparison.Ordinal);
        Assert.Contains("/backup", one.Backups[0].Message, StringComparison.Ordinal);
        Assert.DoesNotContain("/original", one.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("/original", both.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("/backup", both.Backups[0].Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnexpectedErrorIsAProblemWithoutItsRawText()
    {
        using var model = Model((_, _) => throw new InvalidOperationException("0x80070005"));

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.Problem, model.Status);
        Assert.DoesNotContain("0x80070005", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.True(model.UpdateCommand.CanExecute(null));
    }

    [Fact]
    public async Task WhileRunningItShowsProgressAndRefusesASecondRun()
    {
        using var reported = new ManualResetEventSlim();
        using var finish = new ManualResetEventSlim();
        var runs = 0;
        using var model = Model((progress, cancel) =>
        {
            runs++;
            progress.Report(new RunProgress(1, 4));
            reported.Set();
            finish.Wait(cancel);
            return Clean;
        }, Succeeded());

        var running = model.UpdateAsync();
        reported.Wait();
        var second = model.UpdateAsync();

        Assert.True(second.IsCompleted);
        Assert.Equal(LinkStatus.Working, model.Status);
        Assert.True(SpinWait.SpinUntil(() => model.ProgressPercent == 25, TimeSpan.FromSeconds(10)));
        Assert.False(model.UpdateCommand.CanExecute(null));
        finish.Set();
        await running;
        Assert.Equal(1, runs);
        Assert.False(model.IsRunning);
    }

    /// <summary>R-CPY-001.TC-3 (C4): files in use are tried again by themselves, until they are copied.</summary>
    [Fact]
    public async Task FilesInUseAreTriedAgainByThemselves()
    {
        var time = new FakeTime(new(2026, 12, 26, 14, 14, 0, TimeSpan.Zero));
        var runs = 0;
        using var ran = new SemaphoreSlim(0);
        var backup = new BackupFacts(time);
        OneRun run = (_, _) => ++runs < 3 ? new(RunOutcome.CompleteWithSkips, 0, 0, [new("Budget.xlsx", SkipReason.InUse)]) : Clean;
        TaskCard? shown = null;
        using var model = Several(time, [backup], [run], tryAgain: _ => RunDue(shown!, backup, run, isRetry: true));
        shown = model;
        model.PropertyChanged += (_, _) =>
        {
            if (!model.IsRunning)
            {
                ran.Release();
            }
        };

        await model.UpdateAsync();
        await ran.WaitAsync();
        Assert.Contains("Budget.xlsx", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("open in another program", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("tries again", model.Backups[0].Message, StringComparison.Ordinal);

        time.Advance(TimeSpan.FromMinutes(1));
        Assert.True(await ran.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal((2, LinkStatus.UpToDateExcept), (runs, model.Status));

        time.Advance(TimeSpan.FromMinutes(4));
        Assert.True(await ran.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal((3, LinkStatus.UpToDate), (runs, model.Status));

        time.Advance(TimeSpan.FromHours(3));
        Assert.Equal(3, runs);
    }

    /// <summary>R-CPY-001.TC-3 (C7): the missing amount is named, with the folder and what to do.</summary>
    [Theory]
    [InlineData(700, "1 KB")]
    [InlineData(1_500_000_000, "1.4 GB")]
    [InlineData(3_298_534_883_328, "3 TB")]
    public async Task TooLittleRoomNamesTheMissingAmount(long missing, string amount)
    {
        using var model = Model((_, _) => new(RunOutcome.Failed, 0, 0, []) { MissingBytes = missing });

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.Problem, model.Status);
        Assert.Contains("/backup", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains(amount.Replace(".", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, StringComparison.Ordinal), model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Null(model.Backups[0].AnswerText);
        Assert.False(model.Backups[0].AnswerCommand.CanExecute(null));
    }

    /// <summary>R-CPY-002.TC-2 (C5): deleting files set aside is offered; only the user's click does it, and the backup follows.</summary>
    [Fact]
    public async Task DeletingFilesSetAsideIsOfferedAndDoneOnlyWhenAsked()
    {
        SetAsideFile[] offer = [Kept("a"), Kept("b")];
        IReadOnlyList<SetAsideFile>? deleted = null;
        using var model = Model(
            (_, _) => deleted is null ? new(RunOutcome.Failed, 0, 0, []) { MissingBytes = 9, Offer = offer } : Clean,
            makeRoom: files => deleted = files);

        await model.UpdateAsync();

        Assert.Contains("2", model.Backups[0].AnswerText, StringComparison.Ordinal);
        Assert.Contains("cannot be undone", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.True(model.Backups[0].AnswerCommand.CanExecute(null));
        await model.UpdateAsync();
        Assert.Null(deleted);

        await model.Backups[0].AnswerAsync();

        Assert.Equal(offer, deleted);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.Null(model.Backups[0].AnswerText);

        static SetAsideFile Kept(string path) =>
            new("run", path, DateTime.UnixEpoch, Guid.Empty, "Photos", SetAsideReason.Replaced, 30, 1024);
    }

    /// <summary>R-BAK-001.C7, SCR-HOME-01.S11: the first run asks; Update now does not answer, the button does.</summary>
    [Fact]
    public async Task ReplacingAndRemovingFilesOfTheBackupFolderWaitsForTheUser()
    {
        FileEntry[] replaced = [new("a", false, 1, DateTime.UnixEpoch)];
        FileEntry[] removed = [new("b", false, 1, DateTime.UnixEpoch), new("c", false, 1, DateTime.UnixEpoch)];
        var held = new HeldChanges(replaced, removed, []);
        HeldChanges? agreed = null;
        using var model = Model(
            (_, _) => agreed is null ? new(RunOutcome.Held, 0, 0, []) { Held = held } : Clean,
            agree: h => agreed = h);

        await model.UpdateAsync();

        Assert.Equal(LinkStatus.NeedsYou, model.Status);
        Assert.Contains("/backup", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("3 files", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("30 days", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("3 files", model.Backups[0].AnswerText, StringComparison.Ordinal);
        await model.UpdateAsync();
        Assert.Null(agreed);

        await model.Backups[0].AnswerAsync();

        Assert.Same(held, agreed);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.Null(model.Backups[0].AnswerText);
    }

    [Fact]
    public async Task AFileThatNoLongerFitsIsExplained()
    {
        using var model = Model((_, _) => new(RunOutcome.CompleteWithSkips, 1, 0, [new("film.mp4", SkipReason.NoRoom)]));

        await model.UpdateAsync();

        Assert.Contains("film.mp4", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("too little room", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>R-CPY-003.TC-1 (C1): the reason says what is wrong with the name, and that it has to be changed.</summary>
    [Theory]
    [InlineData("Old: list.txt", "“:”")]
    [InlineData("What?/list.txt", "“?”")]
    [InlineData("a\u0007b", "invisible")]
    [InlineData("aux.c", "“aux”")]
    [InlineData("Notes.", "full stop")]
    public async Task ANameThatIsNotAllowedIsExplained(string path, string wrong)
    {
        using var model = Model((_, _) => new(RunOutcome.CompleteWithSkips, 1, 0, [new(path, SkipReason.NameNotAllowed)]));

        await model.UpdateAsync();

        Assert.Contains(path, model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains(wrong, model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("Rename", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>R-CPY-003.TC-2 (C5), and C1 when a run left files for several reasons.</summary>
    [Fact]
    public async Task EachReasonOfARunIsExplained()
    {
        using var model = Model((_, _) => new(RunOutcome.CompleteWithSkips, 1, 0,
        [
            new("film.mp4", SkipReason.TooLarge), new("a:b", SkipReason.NameNotAllowed), new("open.docx", SkipReason.InUse),
            new("c:d", SkipReason.NameNotAllowed),
        ]));

        await model.UpdateAsync();

        var parts = model.Backups[0].Message!.Split("\n\n");
        Assert.Equal(3, parts.Length);
        Assert.Contains("film.mp4", parts[0], StringComparison.Ordinal);
        Assert.Contains("4 GB", parts[0], StringComparison.Ordinal);
        Assert.StartsWith("2 items", parts[1], StringComparison.Ordinal);
        Assert.Contains("a:b", parts[1], StringComparison.Ordinal);
        Assert.Contains("open in another program", parts[2], StringComparison.Ordinal);
    }

    /// <summary>R-RUN-001.C3: ending the app stops the run and waits until its copy is discarded.</summary>
    [Fact]
    public async Task StoppingWaitsForTheRunAndAllowsNoOther()
    {
        using var started = new ManualResetEventSlim();
        var discarded = false;
        using var model = Model((_, cancel) =>
        {
            started.Set();
            cancel.WaitHandle.WaitOne();
            discarded = true;
            return new(RunOutcome.Stopped, 0, 0, []);
        });
        var running = model.UpdateAsync();
        started.Wait();

        Assert.True(model.StopAndWait(TimeSpan.FromSeconds(10)));

        Assert.True(discarded);
        await running;
        Assert.False(model.UpdateCommand.CanExecute(null));
    }

    [Fact]
    public void StoppingWithNothingRunningReturnsAtOnce()
    {
        using var model = Model((_, _) => Clean);

        Assert.True(model.StopAndWait(TimeSpan.Zero));
    }

    [Fact]
    public void TheLastSuccessIsShownFromTheStart()
    {
        using var model = Model((_, _) => Clean, Succeeded());

        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.StartsWith(Texts.StatusUpToDate, model.StatusText, StringComparison.Ordinal);
        Assert.Contains("2026", model.StatusText, StringComparison.Ordinal);
    }

    /// <summary>R-DAT-001.C3: the user is told that the data was damaged and the folders must be compared again.</summary>
    [Fact]
    public async Task DamagedDataIsExplainedForAsLongAsBackSyncRuns()
    {
        var notice = HomeViewModel.NoticeFor(new(StoreState.StartedAgain, "/data/a.db", DamagedCopy: "/data/copy.db"));
        using var model = Model((_, _) => Clean);

        Assert.Contains("/data/copy.db", HomeOf(model, notice).Notice, StringComparison.Ordinal);
        Assert.True(model.UpdateCommand.CanExecute(null));
        await model.UpdateAsync();
        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.Equal(notice, HomeOf(model, notice).Notice);
        Assert.Equal(Texts.HomeTitle, HomeOf(model, notice).Title);
    }

    /// <summary>R-DAT-001.C8: data of a newer version is refused with a message, and nothing is copied.</summary>
    [Theory]
    [InlineData(StoreState.TooNew)]
    [InlineData(StoreState.Unavailable)]
    public async Task WithoutItsDataBackSyncCopiesNothingAndSaysWhy(StoreState state)
    {
        var notice = HomeViewModel.NoticeFor(new(state, "/data/a.db", Error: new IOException("0x80070005")));
        using var model = new TaskCard(null, null, "/original", "/backup", new FakeTime(Now));

        Assert.Equal(LinkStatus.Problem, model.Status);
        Assert.Contains("/data/a.db", HomeOf(model, notice).Notice, StringComparison.Ordinal);
        Assert.DoesNotContain("0x80070005", HomeOf(model, notice).Notice, StringComparison.Ordinal);
        Assert.False(model.UpdateCommand.CanExecute(null));
        await model.UpdateAsync();
        Assert.Equal(LinkStatus.Problem, model.Status);
    }

    [Fact]
    public void ReadyDataNeedsNoNotice() =>
        Assert.Null(HomeViewModel.NoticeFor(new(StoreState.Ready, "/data/a.db")));

    /// <summary>A backup with a success yesterday.</summary>
    private static BackupFacts Succeeded()
    {
        var backup = new BackupFacts(new FakeTime(Now));
        var yesterday = Now.UtcDateTime.AddDays(-1);
        backup.Facts = backup.Facts with
        {
            LastSuccessUtc = yesterday, LastRun = backup.Ended(RunOutcome.Complete) with { EndedUtc = yesterday },
        };
        return backup;
    }

    /// <summary>Keeps the facts of a backup as StoredTask does, with a reminder after 7 days.</summary>
    internal sealed class BackupFacts(TimeProvider time, string folder = "/backup")
    {
        public Guid Id { get; } = Guid.NewGuid();

        public LinkFacts Facts { get; set; } = new(time.GetUtcNow().UtcDateTime, 7);

        /// <summary>What the next look finds away.</summary>
        public IReadOnlyList<AwayFolder>? Leaves { get; set; }

        public Action? Looking { get; set; }

        /// <summary>What the last run was held for.</summary>
        public LargeChange? Large { get; set; }

        /// <summary>It was held before a restart, and nobody has looked yet.</summary>
        public bool IsLargeBefore { get; init; }

        public DestinationFacts Read(bool look)
        {
            if (look)
            {
                Looking?.Invoke();
                Facts = Facts with { Away = Leaves ?? Facts.Away };
            }

            var isHeld = Facts.LastRun?.Outcome == RunOutcome.Held && Large is not null;
            return new(Id, folder, Facts) { IsLargeHeld = isHeld || IsLargeBefore, Large = isHeld ? Large : null };
        }

        public void Reminded() => Facts = Facts with { LastRemindedUtc = time.GetUtcNow().UtcDateTime };

        public StoredRun Ended(RunOutcome outcome) =>
            new(Guid.Empty, Guid.Empty, time.GetUtcNow().UtcDateTime, time.GetUtcNow().UtcDateTime, outcome, 0, 0);

        public BackupRun Record(OneRun run) => (progress, cancel, ended) =>
        {
            var one = RunOne(run, progress, cancel);
            ended(one);
            return [one];
        };

        /// <summary>An error of the run is kept, as StoredTask does.</summary>
        public DestinationRun RunOne(OneRun run, IProgress<RunProgress> progress, CancellationToken cancel)
        {
            RunResult result;
            try
            {
                result = run(progress, cancel);
            }
            catch (InvalidOperationException e)
            {
                return new(Id, folder, null, e);
            }

            Large = result.Large is [var large, ..] ? large : null;
            Facts = result.Outcome == RunOutcome.NotStarted ? Facts with { Away = result.Away } : Facts with
            {
                Away = [],
                LastRun = Ended(result.Outcome) with { Skipped = result.Skipped.Count },
                LastSuccessUtc = result.Outcome == RunOutcome.Complete ? time.GetUtcNow().UtcDateTime : Facts.LastSuccessUtc,
            };
            return new(Id, folder, result);
        }
    }
}
