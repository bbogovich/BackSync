using System.Globalization;
using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-HIST-01: what happened, in sentences (R-HLT-002).</summary>
public class HistoryViewModelTests
{
    private static readonly DateTime Now = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
    private readonly FakeTime _time = new(new DateTimeOffset(Now));
    private readonly FakeHistory _store = new();
    private readonly List<SyncTask> _tasks = [];
    private string? _saved;

    /// <summary>TC-1 (C1, C2, C5), V1: the story of one file, each part of it a sentence.</summary>
    [Fact]
    public async Task TheStoryOfAFileIsReadFromTheSearch()
    {
        var copied = Add(Sync(Now.AddHours(-9)) with { Copied = 1 }, new HistoryItem("Lists/Budget.xlsx", FileAct.Copied, Side.B));
        Add(Sync(Now.AddHours(-8)) with { Asked = 1 }, new HistoryItem("Lists/Budget.xlsx", FileAct.Asked));
        Add(new HistoryEntry(0, HistoryKind.FileAnswer, Now.AddHours(-7))
        {
            Task = "Papers", From = "Laptop", To = "NAS", Path = "Lists/Budget.xlsx", Answer = nameof(FileAnswer.First),
        }, new HistoryItem("Lists/Budget.xlsx", FileAct.Asked));
        Add(Sync(Now.AddHours(-6)) with { Removed = 1 }, new HistoryItem("Lists/Budget.xlsx", FileAct.Removed, Side.A), new("other.txt", FileAct.Removed, Side.A));
        using var page = await Open();

        await Search(page, "budget");

        Assert.Equal(
            [
                @"“Lists\Budget.xlsx” was removed from “Laptop”",
                @"“Lists\Budget.xlsx”: you kept the version in “Laptop”",
                @"You were asked about “Lists\Budget.xlsx”",
                @"“Lists\Budget.xlsx” was copied to “NAS”",
            ],
            page.Rows.Select(r => r.What));
        Assert.All(page.Rows, r => Assert.Equal("Papers", r.TaskText));
        page.Selected = page.Rows[^1];
        await page.Working;
        Assert.Equal("Caught up: 1 file to “NAS”", page.Opened);
        Assert.Equal(_store.Files[copied].Count, page.Files.Count);
    }

    /// <summary>TC-1 (C5): one is one, and many are many.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup, RunOutcome.Complete, 1, 0, 0, 0, 0, "“NAS” was updated: 1 copied")]
    [InlineData(TaskPurpose.Backup, RunOutcome.CompleteWithSkips, 412, 3, 1, 2, 0, "“NAS” was updated: 412 copied, 3 replaced, 1 removed, 2 skipped")]
    [InlineData(TaskPurpose.Backup, RunOutcome.Stopped, 5, 0, 0, 0, 0, "The update of “NAS” did not come to its end: 5 copied")]
    [InlineData(TaskPurpose.Backup, RunOutcome.Stopped, 0, 0, 0, 0, 0, "The update of “NAS” was stopped before anything was changed")]
    [InlineData(TaskPurpose.Backup, RunOutcome.Failed, 0, 0, 0, 0, 0, "The update of “NAS” failed")]
    [InlineData(TaskPurpose.Backup, RunOutcome.Held, 0, 0, 0, 0, 7, "The update of “NAS” had to wait for your answer: you were asked about 7")]
    [InlineData(TaskPurpose.Same, RunOutcome.Complete, 9, 2, 1, 0, 0, "Caught up: 9 files to “NAS”, 2 to “Laptop”, 1 removed")]
    [InlineData(TaskPurpose.Same, RunOutcome.Failed, 0, 0, 0, 0, 0, "Bringing “Laptop” and “NAS” up to date failed")]
    [InlineData(TaskPurpose.Checkpoint, RunOutcome.Complete, 55, 0, 0, 0, 0, "Checkpoint saved on “NAS”: 55 files")]
    [InlineData(TaskPurpose.Checkpoint, RunOutcome.CompleteWithSkips, 1, 0, 0, 3, 0, "Checkpoint saved on “NAS”: 1 file, 3 skipped")]
    [InlineData(TaskPurpose.Checkpoint, RunOutcome.Stopped, 40, 0, 0, 0, 0, "A checkpoint on “NAS” was not finished")]
    public async Task ARunIsASentence(
        TaskPurpose purpose, RunOutcome outcome, int copied, int replaced, int removed, int skipped, int asked, string sentence)
    {
        Add(Sync(Now) with
        {
            Purpose = purpose, Outcome = outcome, Copied = copied, Replaced = replaced, Removed = removed, Skipped = skipped, Asked = asked,
            ToFirst = purpose == TaskPurpose.Same ? replaced : 0,
        });
        using var page = await Open();

        Assert.Equal(sentence, Assert.Single(page.Rows).What);
    }

    /// <summary>C2: answers, arrivals and departures, and files that came back.</summary>
    [Theory]
    [InlineData(HistoryKind.PutBack, 1, null, 0, "1 file was put back in “NAS”")]
    [InlineData(HistoryKind.Restore, 2, null, 0, "You got 2 files back in “NAS”")]
    [InlineData(HistoryKind.Undo, 1, null, 0, "You undid getting files back: 1 file in “NAS” is as it was before")]
    [InlineData(HistoryKind.MatchAnswer, 0, nameof(MatchChoice.Second), 0, "“Laptop” and “NAS” were compared for the first time, and you chose “{0}”")]
    [InlineData(HistoryKind.DriveAnswer, 0, nameof(DriveAnswer.Replacement), 0, "You said that a new drive replaces “NAS”")]
    [InlineData(HistoryKind.DriveLeft, 0, null, 0, "“NAS” is no longer connected")]
    [InlineData(HistoryKind.DriveBack, 0, null, 0.5, "“NAS” is connected again after less than an hour")]
    [InlineData(HistoryKind.DriveBack, 0, null, 1.5, "“NAS” is connected again after 1 hour")]
    [InlineData(HistoryKind.DriveBack, 0, null, 23, "“NAS” is connected again after 23 hours")]
    [InlineData(HistoryKind.PlaceBack, 0, null, 30, "“NAS” can be reached again after 1 day")]
    [InlineData(HistoryKind.PlaceBack, 0, null, 150, "“NAS” can be reached again after 6 days")]
    public async Task EverythingElseIsASentence(HistoryKind kind, int copied, string? answer, double hours, string sentence)
    {
        Add(new HistoryEntry(0, kind, Now)
        {
            From = "Laptop", To = "NAS", Copied = copied, Answer = answer, SinceUtc = Now.AddHours(-hours),
            Outcome = copied > 0 ? RunOutcome.Complete : null,
        });
        using var page = await Open();

        var row = Assert.Single(page.Rows);
        Assert.Equal(sentence.Replace("{0}", Filled(Texts.MatchKeepOn, "NAS"), StringComparison.Ordinal), row.What);
        Assert.Equal("—", row.TaskText);
        Assert.Equal($"{row.When}. {row.What}", row.Announcement);
    }

    /// <summary>Every kind of entry, every way to end, every act and every reason has its words.</summary>
    [Fact]
    public async Task NothingIsWithoutWords()
    {
        HistoryItem[] items =
        [
            .. Enum.GetValues<FileAct>().Where(a => a != FileAct.Skipped).SelectMany(a => new HistoryItem[] { new("a.txt", a, Side.A), new("a.txt", a) }),
            .. Enum.GetNames<SkipReason>().Concat(Enum.GetNames<RestoreReason>()).Distinct().Select(r => new HistoryItem("aux.txt", FileAct.Skipped, null, r)),
        ];
        foreach (var kind in Enum.GetValues<HistoryKind>())
        {
            foreach (var outcome in Enum.GetValues<RunOutcome>())
            {
                foreach (var purpose in Enum.GetValues<TaskPurpose>())
                {
                    Add(new HistoryEntry(0, kind, Now)
                    {
                        From = "Laptop", To = "NAS", Outcome = outcome, Purpose = purpose, MissingBytes = 5_000_000, Path = "a.txt", Answer = "Both",
                    }, items);
                }
            }
        }

        using var page = await Open();

        Assert.Equal(_store.Entries.Count, page.Rows.Count);
        foreach (var row in page.Rows.DistinctBy(r => r.What))
        {
            page.Selected = row;
            await page.Working;
            Assert.Equal(items.Length, page.Files.Count);
            Assert.All(page.Files, f => Assert.DoesNotContain("{", f.Announcement, StringComparison.Ordinal));
        }

        Assert.All(page.Rows, r => Assert.DoesNotContain("{", r.What, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ASkippedFileSaysWhy()
    {
        Add(Sync(Now) with { Skipped = 1, Outcome = RunOutcome.CompleteWithSkips }, new HistoryItem("mail.pst", FileAct.Skipped, null, nameof(SkipReason.InUse)));
        using var page = await Open();

        page.Selected = page.Rows[0];
        await page.Working;

        Assert.Equal($"“mail.pst” was skipped. {Texts.SkipInUse}", Assert.Single(page.Files).Announcement);
        Assert.True(page.HasFiles);
        Assert.Null(page.FilesNote);
    }

    /// <summary>Times are those of the user, and the time of day alone is said only for today.</summary>
    [Fact]
    public async Task TimesAreInTheZoneOfTheUser()
    {
        _time.Zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(13), "test", "test"); // it is 01:00 on the 28th there
        Add(Sync(new(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc)));
        Add(Sync(new(2026, 12, 27, 11, 5, 0, DateTimeKind.Utc)));
        using var page = await Open();

        Assert.Equal(Filled(Texts.TaskToday, new DateTime(2026, 12, 28, 0, 5, 0)), page.Rows[0].When);
        Assert.Equal(Filled(Texts.TaskOn, new DateTime(2026, 12, 27, 23, 0, 0)), page.Rows[1].When);
    }

    /// <summary>E2: a task that was renamed has its new name, one that was removed keeps its last.</summary>
    [Fact]
    public async Task TasksThatWereChangedOrRemovedCanBeChosen()
    {
        var now = new SyncTask(Guid.NewGuid(), "Papers", TaskPurpose.Same, TaskMode.Automatic, null, 30, [], false, Guid.NewGuid(), []);
        _tasks.Add(now);
        Add(Sync(Now) with { TaskId = now.Id, Task = "Documents" });
        Add(Sync(Now.AddDays(-1)) with { TaskId = Guid.NewGuid(), Task = "Music" });
        Add(new HistoryEntry(0, HistoryKind.Restore, Now.AddDays(-2)) { Task = "Papers", To = "Desk", Copied = 1, Outcome = RunOutcome.Complete });
        Add(new HistoryEntry(0, HistoryKind.DriveLeft, Now.AddDays(-3)) { To = "Blue" });
        using var page = await Open();

        Assert.Equal([Texts.HistoryAllTasks, "Music", "Papers"], page.Tasks.Items.Select(t => t.Text));
        Assert.Equal(["Papers", "Music", "Papers", "—"], page.Rows.Select(r => r.TaskText));

        page.Tasks.Chosen = page.Tasks.Items[2];
        Assert.Equal(["Caught up", "You got 1 file back in “Desk”"], page.Rows.Select(r => r.What));
        page.Tasks.Chosen = page.Tasks.Items[1];
        Assert.Equal("Music", Assert.Single(page.Rows).TaskText);
        page.OnlyProblems = true;
        Assert.Empty(page.Rows);
        Assert.Equal(Texts.HistoryNoChoice, page.NoRows);
    }

    [Fact]
    public async Task OnlyProblemsCanBeListed()
    {
        Add(Sync(Now) with { Copied = 1 }, new HistoryItem("a.txt", FileAct.Copied, Side.B));
        Add(Sync(Now) with { Outcome = RunOutcome.Failed });
        Add(Sync(Now) with { Outcome = RunOutcome.CompleteWithSkips, Skipped = 1 }, new HistoryItem("a.txt", FileAct.Skipped, null, nameof(SkipReason.InUse)));
        Add(new HistoryEntry(0, HistoryKind.DriveLeft, Now) { To = "Blue" });
        using var page = await Open();

        page.OnlyProblems = true;
        Assert.Equal(2, page.Rows.Count);
        await Search(page, "a.t");
        Assert.Contains("skipped", Assert.Single(page.Rows).What, StringComparison.Ordinal);
        page.OnlyProblems = false;
        Assert.Equal(2, page.Rows.Count);
    }

    /// <summary>E1: runs are found, too, by the names of their task, folder or drive.</summary>
    [Fact]
    public async Task RunsAreFoundByName()
    {
        Add(Sync(Now) with { To = "Blue drive" });
        Add(Sync(Now) with { Task = "Music" });
        using var page = await Open();

        await Search(page, " BLUE ");
        Assert.Equal("Papers", Assert.Single(page.Rows).TaskText);
        await Search(page, "mus");
        Assert.Equal("Music", Assert.Single(page.Rows).TaskText);
        await Search(page, "");
        Assert.Equal(2, page.Rows.Count);
    }

    /// <summary>S1, S2.</summary>
    [Fact]
    public async Task AnEmptyListSaysWhy()
    {
        using (var empty = await Open())
        {
            Assert.Equal("Nothing has happened yet", empty.NoRows);
            Assert.False(empty.SaveCommand.CanExecute(null));
        }

        Add(Sync(Now));
        using var page = await Open();
        Assert.Null(page.NoRows);
        await Search(page, "nowhere");
        Assert.Equal("No file with that name in the last 90 days", page.NoRows);
    }

    /// <summary>TC-2 (C6): what is listed is saved, with the whole date, and nothing else.</summary>
    [Fact]
    public async Task OnlyWhatIsListedIsSaved()
    {
        Add(Sync(Now) with { Task = "Music", Copied = 3 });
        Add(Sync(Now.AddMinutes(-1)) with { Copied = 2 });
        Add(new HistoryEntry(0, HistoryKind.DriveLeft, Now.AddMinutes(-2)) { To = "Blue" });
        using var page = await Open();

        page.Tasks.Chosen = page.Tasks.Items.First(t => t.Text == "Papers");
        page.SaveCommand.Execute(null);
        var date = Filled(Texts.TaskOn, Now.AddMinutes(-1));
        Assert.Equal($"{date} · Papers · Caught up: 2 files to “NAS”{Environment.NewLine}", _saved);

        page.Tasks.Chosen = page.Tasks.Items[0];
        page.SaveCommand.Execute(null);
        Assert.Equal(3, _saved!.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.EndsWith($" · “Blue” is no longer connected{Environment.NewLine}", _saved, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ATextThatCannotBeSavedIsTold()
    {
        Add(Sync(Now));
        var page = new HistoryViewModel(_store, () => _tasks, _ => throw new IOException(), _time);
        await page.Working;

        page.SaveCommand.Execute(null);

        Assert.Equal("The history could not be saved. Choose another folder, then try again.", page.Problem);
        page.Dispose();
    }

    [Fact]
    public async Task AHistoryThatCannotBeReadIsTold()
    {
        _store.IsBroken = true;
        using var page = await Open();

        Assert.Equal(Texts.HistoryUnreadable, page.NoRows);
        await Search(page, ".txt");
        Assert.Empty(page.Rows);
    }

    /// <summary>SCR-HIST-01: a check and what was copied again are entries like others (R-HLT-003).</summary>
    [Fact]
    public async Task ChecksOfADriveAreToldAsSentences()
    {
        var check = new HistoryEntry(0, HistoryKind.Check, Now) { To = "Blue", Outcome = RunOutcome.Complete, Copied = 9 };
        var repair = check with { Kind = HistoryKind.Repair, Outcome = RunOutcome.CompleteWithSkips, Copied = 1, Skipped = 1 };
        Add(check);
        Add(check with { StartedUtc = Now.AddHours(-1), Outcome = RunOutcome.CompleteWithSkips, Skipped = 1, Asked = 2 },
            new HistoryItem("Docs/a.txt", FileAct.Skipped, null, nameof(DamageReason.Unreadable)));
        Add(check with { StartedUtc = Now.AddHours(-2), Outcome = RunOutcome.Stopped, Copied = 1 });
        Add(repair with { StartedUtc = Now.AddHours(-3) },
            new HistoryItem("b.txt", FileAct.Replaced, Side.B), new HistoryItem("c.txt", FileAct.Skipped, null, nameof(RestoreReason.ChangedSince)));
        using var page = await Open();

        Assert.Equal(
            [
                "“Blue” was checked: 9 files read, all fine", "“Blue” was checked: 9 files read, 1 damaged or missing, 2 not compared",
                "The check of “Blue” was stopped: 1 file read", "1 file was copied again on “Blue”: 1 skipped",
            ],
            page.Rows.Select(r => r.What));
        List<(string?, string)> files = [];
        foreach (var row in page.Rows)
        {
            page.Selected = row;
            await page.Working;
            files.Add((page.FilesNote, string.Join(" | ", page.Files.Select(f => f.Announcement))));
        }

        Assert.Equal(
            [
                (Texts.HistoryFilesCheck, ""), (Texts.HistoryFilesCheck, $@"“Docs\a.txt”: {Texts.DamageUnreadable}"),
                (Texts.HistoryFilesCheck, ""),
                (null, $"“b.txt” was replaced in “Blue” | “c.txt” was skipped. {Texts.CheckLeftChanged}"),
            ],
            files);
    }

    /// <summary>The files of a checkpoint are not noted one by one, and a file that could not be noted is not kept secret.</summary>
    [Fact]
    public async Task WhatTheListOfFilesLacksIsTold()
    {
        Add(Sync(Now) with { Purpose = TaskPurpose.Checkpoint, Copied = 9 });
        Add(Sync(Now.AddHours(-1)) with { Copied = 2 }, new HistoryItem("a.txt", FileAct.Copied, Side.B));
        Add(new HistoryEntry(0, HistoryKind.DriveLeft, Now.AddHours(-2)) { To = "Blue" });
        using var page = await Open();
        string[] notes = [Texts.HistoryFilesCheckpoint, Texts.HistoryFilesMissing, Texts.HistoryFilesNone];

        for (var i = 0; i < notes.Length; i++)
        {
            page.Selected = page.Rows[i];
            await page.Working;
            Assert.Equal(notes[i], page.FilesNote);
        }

        page.Selected = null;
        await page.Working;
        Assert.Null(page.Opened);
        Assert.Null(page.FilesNote);
    }

    /// <summary>No more files are listed than anybody reads, and that there are more is said.</summary>
    [Fact]
    public async Task ASearchThatFindsTooMuchSaysSo()
    {
        Add(Sync(Now), [.. Enumerable.Range(0, HistoryViewModel.MostFound + 1).Select(i => new HistoryItem($"a{i}.txt", FileAct.Copied, Side.B))]);
        using var page = await Open();

        await Search(page, ".txt");
        Assert.Equal(HistoryViewModel.MostFound, page.Rows.Count);
        Assert.Contains(HistoryViewModel.MostFound.ToString("N0", CultureInfo.CurrentCulture), page.Note!, StringComparison.Ordinal);
        await Search(page, "a77.");
        Assert.Null(page.Note);
    }

    /// <summary>I1: Home has the way there and back.</summary>
    [Fact]
    public async Task HomeOpensTheHistory()
    {
        using var home = TaskCardTests.WithoutContext(() => new HomeViewModel(
            [], _time, historyOf: () => new HistoryViewModel(_store, () => _tasks, null, _time)));
        home.HistoryCommand.Execute(null);
        var page = Assert.IsType<HistoryViewModel>(home.Page);
        await page.Working;
        Assert.False(page.SaveCommand.CanExecute(null));

        home.BackCommand.Execute(null);
        Assert.Null(home.Page);
        using var without = TaskCardTests.WithoutContext(() => new HomeViewModel([], _time));
        Assert.False(without.HistoryCommand.CanExecute(null));
    }

    private static string Filled(string text, object value) => string.Format(CultureInfo.CurrentCulture, text, value);

    private static HistoryEntry Sync(DateTime started) => new(0, HistoryKind.Run, started)
    {
        Task = "Papers", From = "Laptop", To = "NAS", Purpose = TaskPurpose.Same, Outcome = RunOutcome.Complete,
    };

    private static async Task Search(HistoryViewModel page, string text)
    {
        page.Search = text;
        await page.Working;
    }

    private long Add(HistoryEntry entry, params HistoryItem[] files)
    {
        var id = _store.Entries.Count + 1;
        _store.Entries.Add(entry with { Id = id });
        _store.Files[id] = files;
        return id;
    }

    private async Task<HistoryViewModel> Open()
    {
        var page = new HistoryViewModel(_store, () => _tasks, text => _saved = text, _time);
        await page.Working;
        return page;
    }

    private sealed class FakeHistory : IHistoryStore
    {
        public List<HistoryEntry> Entries { get; } = [];

        public Dictionary<long, IReadOnlyList<HistoryItem>> Files { get; } = [];

        public bool IsBroken { get; set; }

        public IReadOnlyList<HistoryEntry> GetHistory() =>
            IsBroken ? throw new IOException() : [.. Entries.OrderByDescending(e => e.StartedUtc)];

        public IReadOnlyList<HistoryItem> GetHistoryFiles(long entryId) => Files[entryId];

        public IReadOnlyList<FoundInHistory> FindInHistory(string text, int limit, CancellationToken cancellationToken) =>
            IsBroken ? throw new IOException() :
            [
                .. GetHistory().SelectMany(e => Files[e.Id].Select(f => new FoundInHistory(e, f, e.StartedUtc)))
                    .Where(f => f.Item.Path.Contains(text, StringComparison.OrdinalIgnoreCase)).Take(limit),
            ];

        public long AddHistory(HistoryEntry entry) => throw new NotSupportedException();

        public void AddNote(HistoryNote note) => throw new NotSupportedException();

        public void EndHistory(long entryId, HistoryEnd result) => throw new NotSupportedException();

        public void CutHistory(long entryId) => throw new NotSupportedException();

        public void RemoveHistory(long entryId) => throw new NotSupportedException();

        public void NotePresence(string key, string name, bool isDrive, bool isPresent, DateTime? seenUtc, DateTime nowUtc) =>
            throw new NotSupportedException();

        public void DeleteHistory(DateTime beforeUtc) => throw new NotSupportedException();
    }
}
