using System.Diagnostics;
using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store.Tests;

/// <summary>R-HLT-002 for the store: what is kept, what is found and what is deleted.</summary>
public sealed class HistoryTests : TempFolder
{
    private static readonly DateTime Noon = Samples.Noon;

    private static readonly Guid Link = Guid.NewGuid();

    /// <summary>TC-2 (C3): what started more than 90 days ago goes, with its files, and nothing else.</summary>
    [Fact]
    public void EntriesOlderThan90DaysAreDeleted()
    {
        using var store = Open();
        var old = Finished(store, Noon.AddDays(-100), Copied("old.txt"));
        var kept = Finished(store, Noon.AddDays(-89), Copied("new.txt"));

        store.DeleteHistory(Noon.AddDays(-HistoryLog.Days));

        Assert.Equal([kept], store.GetHistory().Select(e => e.Id));
        Assert.Empty(store.GetHistoryFiles(old));
        Assert.Equal("new.txt", Assert.Single(Find(store, ".txt")).Item.Path);
        Assert.Equal("1", Ask("SELECT count(*) FROM history_item"));
    }

    /// <summary>
    /// C3 with R-HLT-001.C1: a task that has not run for four years still says so. Of the runs of each link, only the last
    /// one and the last finished one stay.
    /// </summary>
    [Fact]
    public void AfterFourYearsTheLastRunAndTheLastSuccessAreStillKnown()
    {
        using var store = Open();
        var link = Samples.AddTask(store).Links[0].Id;
        var other = Samples.AddTask(store).Links[0].Id;
        var then = Noon.AddYears(-4);
        var early = Run(store, link, then.AddDays(-2), RunOutcome.Complete);
        var success = Run(store, link, then.AddDays(-1), RunOutcome.Complete);
        _ = Run(store, link, then.AddHours(-1), RunOutcome.Failed);
        var last = Run(store, link, then, RunOutcome.Failed);
        var only = Run(store, other, then, RunOutcome.Stopped);
        store.SaveBaseline(link, [Samples.Entry("a.txt")]);

        store.DeleteHistory(Noon.AddDays(-HistoryLog.Days));

        Assert.Equal(last, store.GetLastRun(link)!.Id);
        Assert.Equal(success, store.GetLastFinishedRun(link)!.Id);
        Assert.Equal(only, store.GetLastRun(other)!.Id);
        Assert.Equal("3", Ask("SELECT count(*) FROM run"));
        Assert.Equal("0", Ask($"SELECT count(*) FROM run WHERE id = '{early}'"));
        var known = store.GetTasks()[0].Links[0];
        Assert.Equal((then.AddMinutes(1), then.AddDays(-1).AddMinutes(1)), (known.LastRunUtc, known.LastSuccessUtc));
        Assert.Single(store.GetBaseline(link));
    }

    /// <summary>TC-2 (C4): among 500,000 files a search by a part of the name takes less than 2 seconds.</summary>
    [Fact]
    public void ASearchAmong500000FilesTakesLessThanTwoSeconds()
    {
        using var store = Open();
        for (var i = 0; i < 10; i++)
        {
            _ = Finished(store, Noon.AddDays(i - 10), Copied($"start{i}.txt"));
        }

        _ = Ask("""
            WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 500000)
            INSERT INTO history_item (history_id, number, path, act, side, reason, seconds)
            SELECT (SELECT min(id) FROM history) + i % 10, i, 'Documents/Projects/Year ' || (i % 40) || '/Report ' || i || '.docx', 'Copied', 'B', NULL, i / 100 FROM n;
            """);

        var watch = Stopwatch.StartNew();
        var none = Find(store, "not there");
        var whole = watch.Elapsed;
        var found = Find(store, "report 499999");

        Assert.Empty(none);
        Assert.Equal("Documents/Projects/Year 39/Report 499999.docx", Assert.Single(found).Item.Path);
        Assert.True(whole < TimeSpan.FromSeconds(2), $"{whole}");
    }

    /// <summary>C4: any part of the path counts, in any case and in the form of a Mac too, the latest first.</summary>
    [Fact]
    public void FilesAreFoundByAPartOfTheirNameInAnyCase()
    {
        using var store = Open();
        _ = Finished(store, Noon.AddDays(-2), Copied("Taxes/\u00DCbersicht 100%.xlsx"), Copied("b.txt"));
        _ = Finished(store, Noon, new HistoryItem("Taxes/\u00DCbersicht 100%.xlsx", FileAct.Replaced, Side.B));

        Assert.Equal([FileAct.Replaced, FileAct.Copied], Find(store, "\u00FCBER").Select(f => f.Item.Act));
        Assert.Equal(2, Find(store, "u\u0308bersicht").Count);
        Assert.Equal(2, Find(store, "taxes\\").Count);
        Assert.Equal(2, Find(store, " 100%. ").Count);
        Assert.Empty(Find(store, "1_0%"));
        Assert.Single(store.FindInHistory("bersicht", 1, default));
        Assert.Equal(Noon.AddSeconds(3), Find(store, "bersicht")[0].AtUtc);
        Assert.Throws<OperationCanceledException>(() => store.FindInHistory("b", 9, new CancellationToken(true)));
    }

    /// <summary>C5: a run that found nothing to do is not listed, one that failed or was stopped is.</summary>
    [Theory]
    [InlineData(RunOutcome.Complete, 0)]
    [InlineData(RunOutcome.Failed, 1)]
    [InlineData(RunOutcome.Stopped, 1)]
    public void ARunWithNothingToDoIsNotListed(RunOutcome outcome, int listed)
    {
        using var store = Open();
        var id = store.AddHistory(Entry(Noon));

        store.EndHistory(id, new HistoryEnd(Noon.AddMinutes(1), outcome));

        Assert.Equal(listed, store.GetHistory().Count);
    }

    /// <summary>
    /// C1 and C5: the same files left run after run are listed once and do not make the database grow. A change among them
    /// is a new entry, and each entry still knows what it had left.
    /// </summary>
    [Fact]
    public void WhatIsLeftRunAfterRunIsKeptOnce()
    {
        using var store = Open();
        HistoryItem open = new("open.pst", FileAct.Skipped, Reason: nameof(SkipReason.InUse));
        HistoryItem denied = new("denied.txt", FileAct.Skipped, Reason: nameof(SkipReason.CopyFailed));
        var first = Leaves(store, Noon, open, denied);
        for (var i = 1; i < 50; i++)
        {
            _ = Leaves(store, Noon.AddMinutes(i), denied, open);
        }

        Assert.Equal([first], store.GetHistory().Select(e => e.Id));
        Assert.Equal("2", Ask("SELECT count(*) FROM history_left"));

        var fewer = Leaves(store, Noon.AddHours(2), denied);
        var again = Leaves(store, Noon.AddHours(3), open, denied);

        Assert.Equal([again, fewer, first], store.GetHistory().Select(e => e.Id));
        Assert.Equal([2, 1, 2], store.GetHistory().Select(e => e.Skipped));
        Assert.Equal([denied], store.GetHistoryFiles(fewer));
        Assert.Equal(["denied.txt", "open.pst"], store.GetHistoryFiles(first).Select(f => f.Path));
        Assert.Equal(["denied.txt", "open.pst"], store.GetHistoryFiles(again).Select(f => f.Path));
        Assert.Equal("3", Ask("SELECT count(*) FROM history_left"));
        Assert.Equal([again, first], Find(store, "open").Select(f => f.Entry.Id));

        // What a remaining entry had left stays when the first of them goes.
        store.DeleteHistory(Noon.AddHours(1));
        Assert.Equal([denied], store.GetHistoryFiles(fewer));
        Assert.Equal([fewer], Find(store, "denied").Select(f => f.Entry.Id));
        store.DeleteHistory(Noon.AddHours(4));
        Assert.Equal("0", Ask("SELECT count(*) FROM history_left"));
    }

    /// <summary>TC-1 (C7, M-HIS-1.I1): one that was cut off says what was done until then, after the next start.</summary>
    [Fact]
    public void AnEntryThatWasCutOffReadsAsStoppedWithWhatWasDone()
    {
        using (var store = Open())
        {
            var id = store.AddHistory(Entry(Noon));
            store.AddNote(new(id, 0, 1, Copied("a.txt")));
            store.AddNote(new(id, 1, 2, new("b.txt", FileAct.Replaced, Side.A)));
            store.AddNote(new(id, 2, 5, new("c.txt", FileAct.Removed, Side.B)));
            store.AddNote(new(id, 3, 7, new("d.txt", FileAct.Asked)));
            Assert.Empty(store.GetHistory()); // it is still going on
            Assert.Empty(Find(store, "a.txt"));
        }

        using var next = Open();

        var entry = Assert.Single(next.GetHistory());
        Assert.Equal((RunOutcome.Stopped, Noon.AddSeconds(7)), (entry.Outcome, entry.EndedUtc));
        Assert.Equal((1, 1, 1, 1, 1), (entry.Copied, entry.Replaced, entry.Removed, entry.Asked, entry.ToFirst));
        Assert.Equal(["a.txt", "b.txt", "c.txt", "d.txt"], next.GetHistoryFiles(entry.Id).Select(f => f.Path));
    }

    [Fact]
    public void AnEntryThatIsCutIsListedAtOnceAndOneThatIsForgottenNever()
    {
        using var store = Open();
        var cut = store.AddHistory(Entry(Noon));
        store.AddNote(new(cut, 0, 1, Copied("a.txt")));
        var forgotten = store.AddHistory(Entry(Noon));

        store.CutHistory(cut);
        store.RemoveHistory(forgotten);

        Assert.Equal((cut, RunOutcome.Stopped, 1), Assert.Single(store.GetHistory()) is var e ? (e.Id, e.Outcome, e.Copied) : default);
        Assert.Equal("1", Ask("SELECT count(*) FROM history"));
    }

    /// <summary>C7: one transaction for the note and what the store remembers: neither is there without the other.</summary>
    [Fact]
    public void ANoteIsWrittenWithTheBaselineOrNotAtAll()
    {
        using var store = Open();
        var link = Samples.AddTask(store).Links[0].Id;
        var id = store.AddHistory(Entry(Noon));
        store.SaveBaseline(link, [Samples.Entry("a.txt")], new(id, 0, 1, Copied("a.txt")));

        Assert.ThrowsAny<SqliteException>(() =>
            store.SaveBaseline(link, [Samples.Entry("b.txt")], new(id + 9, 0, 1, Copied("b.txt"))));
        Assert.ThrowsAny<SqliteException>(() => store.SaveBaseline(Guid.NewGuid(), [Samples.Entry("c.txt")], new(id, 1, 1, Copied("c.txt"))));

        Assert.Equal(["a.txt"], store.GetBaseline(link).Select(e => e.Path));
        store.CutHistory(id);
        Assert.Equal([Copied("a.txt")], store.GetHistoryFiles(id));
    }

    /// <summary>C2: leaving and coming back are each told once, also after more than 90 days.</summary>
    [Fact]
    public void ADriveThatLeavesAndComesBackIsToldOnceEach()
    {
        using var store = Open();
        store.NotePresence("k", "Home", isDrive: true, isPresent: true, null, Noon);
        Assert.Empty(store.GetHistory());

        store.NotePresence("k", "Home", isDrive: true, isPresent: false, Noon.AddMinutes(-2), Noon);
        store.NotePresence("k", "Home", isDrive: true, isPresent: false, Noon.AddMinutes(-2), Noon.AddHours(1));
        store.DeleteHistory(Noon.AddDays(10));
        store.NotePresence("k", "Home", isDrive: true, isPresent: true, null, Noon.AddDays(200));
        store.NotePresence("k", "Home", isDrive: true, isPresent: true, null, Noon.AddDays(201));
        store.NotePresence("n", "NAS", isDrive: false, isPresent: false, null, Noon.AddDays(202));

        var entries = store.GetHistory();
        Assert.Equal([HistoryKind.PlaceLeft, HistoryKind.DriveBack], entries.Select(e => e.Kind));
        Assert.Equal(("NAS", Noon.AddDays(202)), (entries[0].To, entries[0].StartedUtc));
        Assert.Equal(("Home", Noon.AddMinutes(-2)), (entries[1].To, entries[1].SinceUtc));
    }

    /// <summary>The entry keeps the names of a task that is gone since.</summary>
    [Fact]
    public void EntriesOutliveTheirTask()
    {
        using var store = Open();
        var task = Samples.AddTask(store);
        var entry = Entry(Noon) with { TaskId = task.Id, LinkId = task.Links[0].Id, Task = "Papers", From = "Documents", To = "NAS" };
        var id = store.AddHistory(entry);
        store.AddNote(new(id, 0, 1, Copied("a.txt")));
        store.EndHistory(id, new HistoryEnd(Noon.AddMinutes(1), RunOutcome.Complete) { Copied = 1 });

        store.RemoveTask(task.Id);

        Assert.Equal(
            entry with { Id = id, EndedUtc = Noon.AddMinutes(1), Outcome = RunOutcome.Complete, Copied = 1 }, Assert.Single(store.GetHistory()));
        Assert.Single(store.GetHistoryFiles(id));
    }

    /// <summary>A database of the version before keeps its runs, its baseline and its questions.</summary>
    [Fact]
    public void TheVersionBeforeIsUpgradedWithoutLoss()
    {
        var before = Layout.Steps.TakeWhile(s => !s.Contains("CREATE TABLE history", StringComparison.Ordinal)).ToArray();
        Assert.NotEqual(Layout.Steps.Count, before.Length);
        Guid link, run;
        var question = new SyncQuestion(QuestionKind.TwoVersions, "q.txt", new("q.txt", false, 1, Noon), new("q.txt", false, 2, Noon));
        using (var older = (SqliteStore)SqliteStore.Open(Folder, TimeProvider.System, before).Store!)
        {
            link = Samples.AddTask(older).Links[0].Id;
            run = Run(older, link, Noon, RunOutcome.Complete);
            older.SaveBaseline(link, [Samples.Entry("a.txt")]);
            older.SaveQuestion(new(Guid.NewGuid(), link, question, Noon));
        }

        using var store = Open();

        Assert.Equal(run, store.GetLastFinishedRun(link)!.Id);
        Assert.Equal("a.txt", Assert.Single(store.GetBaseline(link)).Path);
        Assert.Equal(question, Assert.Single(store.GetQuestions()).Asked);
        Assert.Empty(store.GetHistory());
        _ = Finished(store, Noon, Copied("b.txt"));
        Assert.Single(store.GetHistory());
    }

    private static HistoryItem Copied(string path) => new(path, FileAct.Copied, Side.B);

    private static HistoryEntry Entry(DateTime started) => new(0, HistoryKind.Run, started) { LinkId = Link, Purpose = TaskPurpose.Backup };

    private static long Finished(SqliteStore store, DateTime started, params HistoryItem[] files)
    {
        var id = store.AddHistory(Entry(started));
        for (var i = 0; i < files.Length; i++)
        {
            store.AddNote(new(id, i, 3 + i, files[i]));
        }

        store.EndHistory(id, new HistoryEnd(started.AddMinutes(1), RunOutcome.Complete) { Copied = files.Length });
        return id;
    }

    private static long Leaves(SqliteStore store, DateTime started, params HistoryItem[] left)
    {
        var id = store.AddHistory(Entry(started));
        store.EndHistory(id, new HistoryEnd(started.AddSeconds(1), RunOutcome.CompleteWithSkips) { Left = left });
        return id;
    }

    private static Guid Run(SqliteStore store, Guid link, DateTime started, RunOutcome outcome)
    {
        var id = Guid.NewGuid();
        store.StartRun(id, link, started);
        store.FinishRun(id, started.AddMinutes(1), new RunResult(outcome, 1, 0, []));
        return id;
    }

    private static IReadOnlyList<FoundInHistory> Find(SqliteStore store, string text) => store.FindInHistory(text, 1000, default);

    private SqliteStore Open() => (SqliteStore)SqliteStore.Open(Folder, TimeProvider.System).Store!;

    private string? Ask(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={Path.Combine(Folder, "backsync.db")};Pooling=False");
        connection.Open();
        using var command = new SqliteCommand(sql, connection);
        return Convert.ToString(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
