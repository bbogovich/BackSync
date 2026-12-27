using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store.Tests;

public sealed class SqliteStoreTests : TempFolder
{
    [Fact]
    public void WhatWasSavedIsThereAfterOpeningItAgain()
    {
        SyncTask task;
        IReadOnlyList<Place> places;
        using (var store = Open())
        {
            task = Samples.AddTask(store);
            places = store.GetPlaces();
            store.SaveBaseline(task.Links[0].Id, [Samples.Entry("a.txt") with { Hash = "abc" }, new("b", true, 0, Samples.Noon, 0, Samples.Noon)]);
        }

        using var again = Open();
        Assert.Equal(places, again.GetPlaces());
        Assert.Equal(["Documents", "NAS"], places.Select(p => p.Name));
        Assert.Equivalent(task, Assert.Single(again.GetTasks()), strict: true);
        Assert.Equal(
            [Samples.Entry("a.txt") with { Hash = "abc" }, new("b", true, 0, Samples.Noon, 0, Samples.Noon)],
            again.GetBaseline(task.Links[0].Id));
    }

    /// <summary>R-RUN-002.C6, R-RUN-001.C6: what holds for all tasks is kept over a restart.</summary>
    [Fact]
    public void TheSettingsAreThereAfterOpeningItAgain()
    {
        using (var store = Open())
        {
            Assert.Equal(new AppSettings(null, false, true), store.GetSettings());
            store.ChangeSettings(s => s with { PausedSinceUtc = Samples.Noon });
            store.ChangeSettings(s => s with { IsPauseReminded = true, IsEasyOnBattery = false });
        }

        using var again = Open();
        Assert.Equal(new AppSettings(Samples.Noon, true, false), again.GetSettings());
        again.ChangeSettings(s => s with { PausedSinceUtc = null });
        Assert.False(again.GetSettings().IsPaused);
    }

    /// <summary>SCR-SET-01.E2, E3, R-DAT-001.C4: so are the days, the names to leave out and which computer this is.</summary>
    [Fact]
    public void WhatIsSetForNewTasksAndNamesIsKept()
    {
        var computer = Guid.NewGuid();
        var rules = new LeaveOutRules(false, ["*.iso", "Zwischenablage \u201cx\u201d"]);
        using (var store = Open())
        {
            store.ChangeSettings(s => s with { KeepDays = 0, LeaveOut = rules, ComputerId = computer });
        }

        using var again = Open();
        Assert.Equal(new AppSettings { KeepDays = 0, LeaveOut = rules, ComputerId = computer }, again.GetSettings());
    }

    /// <summary>SCR-TASK-01.S3: with a task goes all that is known about it, but no place and nothing of another task.</summary>
    [Fact]
    public void ARemovedTaskLeavesNothingBehindButItsPlaces()
    {
        using var store = Open();
        var (gone, kept) = (Samples.AddTask(store), Samples.AddTask(store));
        foreach (var link in new[] { gone.Links[0].Id, kept.Links[0].Id })
        {
            store.SaveBaseline(link, [Samples.Entry("a.txt")]);
            store.AddRecentChange(link, new SidePath(Side.A, "b.txt"), Samples.Noon);
            store.SetWaiting(link, [new SidePath(Side.A, "c.txt")]);
            store.StartRun(Guid.NewGuid(), link, Samples.Noon);
        }

        store.RemoveTask(gone.Id);

        Assert.Equal(kept.Id, Assert.Single(store.GetTasks()).Id);
        Assert.Equal(4, store.GetPlaces().Count);
        var (from, other) = (gone.Links[0].Id, kept.Links[0].Id);
        Assert.Empty(store.GetBaseline(from));
        Assert.Empty(store.GetRecentChanges(from, Samples.Noon));
        Assert.Empty(store.GetWaiting(from));
        Assert.Null(store.GetLastRun(from));
        Assert.Single(store.GetBaseline(other));
        Assert.Single(store.GetWaiting(other));
        Assert.NotNull(store.GetLastRun(other));
    }

    [Fact]
    public void PathsThatDifferOnlyInCaseAreOneEntry()
    {
        using var store = Open();
        var link = Samples.AddTask(store).Links[0].Id;

        store.SaveBaseline(link, [Samples.Entry("Übung.txt", 1)]);
        store.SaveBaseline(link, [Samples.Entry("übung.TXT", 2)]);
        Assert.Equal([Samples.Entry("übung.TXT", 2)], store.GetBaseline(link));

        store.SaveBaseline(link, [Samples.Entry("U\u0308bung.txt", 2)]); // as a Mac writes it
        Assert.Single(store.GetBaseline(link));
        store.RemoveFromBaseline(link, ["ÜBUNG.txt"]);
        Assert.Empty(store.GetBaseline(link));
    }

    [Fact]
    public void ABaselineChangeThatFailsHalfWayChangesNothing()
    {
        using var store = Open();
        var link = Samples.AddTask(store).Links[0].Id;

        Assert.Throws<InvalidOperationException>(() => store.SaveBaseline(link, FailAfterOne()));
        Assert.Empty(store.GetBaseline(link));

        static IEnumerable<BaselineEntry> FailAfterOne()
        {
            yield return Samples.Entry("a.txt");
            throw new InvalidOperationException();
        }
    }

    [Fact]
    public void ARunSetsTheTimesOfItsLink()
    {
        using var store = Open();
        var link = Samples.AddTask(store).Links[0].Id;
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());

        store.StartRun(first, link, Samples.Noon);
        store.FinishRun(first, Samples.Noon.AddMinutes(1), new RunResult(RunOutcome.Complete, 3, 2, []));
        store.StartRun(second, link, Samples.Noon.AddHours(1));
        store.FinishRun(second, Samples.Noon.AddHours(2), new RunResult(RunOutcome.CompleteWithSkips, 1, 0, [new("a", SkipReason.InUse), new("b", SkipReason.Link)]));

        var saved = store.GetTasks()[0].Links[0];
        Assert.Equal(Samples.Noon.AddHours(2), saved.LastRunUtc);
        Assert.Equal(Samples.Noon.AddMinutes(1), saved.LastSuccessUtc);
        Assert.Equal(
            new StoredRun(second, link, Samples.Noon.AddHours(1), Samples.Noon.AddHours(2), RunOutcome.CompleteWithSkips, 1, 0, 2),
            store.GetLastRun(link));
    }

    /// <summary>R-CHK-002.C2, C5: the order of the runs counts and not their times, because the clock can be set back.</summary>
    [Fact]
    public void TheLastFinishedRunIsFoundBehindLaterOnes()
    {
        using var store = Open();
        var link = Samples.AddTask(store).Links[0].Id;
        Assert.Null(store.GetLastFinishedRun(link));
        Save(Samples.Noon.AddYears(5), RunOutcome.Complete);
        var finished = Save(Samples.Noon, RunOutcome.CompleteWithSkips);
        Save(Samples.Noon.AddDays(1), RunOutcome.Failed);
        var stopped = Save(Samples.Noon.AddDays(-1), RunOutcome.Stopped);

        Assert.Equal((finished, Samples.Noon), (store.GetLastFinishedRun(link)!.Id, store.GetLastFinishedRun(link)!.StartedUtc));
        Assert.Equal(stopped, store.GetLastRun(link)!.Id);

        var nothing = Guid.NewGuid();
        store.StartRun(nothing, link, Samples.Noon);
        store.RemoveRun(nothing);
        Assert.Equal(stopped, store.GetLastRun(link)!.Id);

        Guid Save(DateTime at, RunOutcome outcome)
        {
            var id = Guid.NewGuid();
            store.StartRun(id, link, at);
            store.FinishRun(id, at.AddMinutes(1), new RunResult(outcome, 0, 0, []));
            return id;
        }
    }

    /// <summary>R-SAF-002.C3: what the last hour removed and what waits is known after a restart, for each link by itself.</summary>
    [Fact]
    public void RecentAndWaitingChangesOutliveARestart()
    {
        Guid link;
        SidePath old = new(Side.A, "old"), a = new(Side.A, "a"), b = new(Side.B, "a");
        using (var store = Open())
        {
            link = Samples.AddTask(store).Links[0].Id;
            store.AddRecentChange(link, old, Samples.Noon);
            store.AddRecentChange(link, a, Samples.Noon.AddMinutes(30));
            store.AddRecentChange(link, a, Samples.Noon.AddMinutes(50));
            store.AddRecentChange(link, b, Samples.Noon.AddMinutes(50));
            store.SetWaiting(link, [old, a]);
            store.SetWaiting(link, [a, b]);
        }

        using var again = Open();
        Assert.Equal([a, b], again.GetRecentChanges(link, Samples.Noon.AddMinutes(40)).OrderBy(c => c.Arose));
        Assert.Equal([a, b], again.GetWaiting(link).OrderBy(c => c.Arose));
        Assert.Empty(again.GetRecentChanges(Guid.NewGuid(), Samples.Noon));
        Assert.Empty(again.GetWaiting(Guid.NewGuid()));

        again.ForgetRecentChanges(link);
        again.SetWaiting(link, []);
        Assert.Empty(again.GetRecentChanges(link, DateTime.UnixEpoch));
        Assert.Empty(again.GetWaiting(link));
    }

    /// <summary>R-SAF-001.C3, M-QUE-1.I1: a question and its answer are known after a restart, and there is one for each path.</summary>
    [Fact]
    public void QuestionsAboutFilesOutliveARestart()
    {
        OpenQuestion first, second;
        using (var store = Open())
        {
            var link = Samples.AddTask(store).Links[0].Id;
            var file = new FileEntry("Budget.xlsx", false, 12, Samples.Noon.AddTicks(1));
            first = new(Guid.NewGuid(), link, new(QuestionKind.TwoVersions, "Budget.xlsx", file, file with { Path = "budget.xlsx", Size = 13 }), Samples.Noon);
            second = new(Guid.NewGuid(), link, new(QuestionKind.EditedAndDeleted, "d", null, new("d", true, 5, Samples.Noon)), Samples.Noon.AddDays(1));
            store.SaveQuestion(second);
            store.SaveQuestion(first with { Id = Guid.NewGuid(), Asked = first.Asked with { Path = "BUDGET.xlsx" } });
            store.SaveQuestion(first);
            Assert.True(store.AnswerQuestion(second.Id, FileAnswer.Delete));
        }

        using var again = Open();
        Assert.Equal([first, second with { Answer = FileAnswer.Delete }], again.GetQuestions());

        // An answer to a question that has been asked again since counts for nothing.
        var asked = second with { Id = Guid.NewGuid() };
        again.SaveQuestion(asked);
        Assert.False(again.AnswerQuestion(second.Id, FileAnswer.Second));
        Assert.Equal([first, asked], again.GetQuestions());

        again.RemoveQuestion(first.Id);
        Assert.Equal([asked], again.GetQuestions());
    }

    /// <summary>A question goes with the folders it is about.</summary>
    [Fact]
    public void QuestionsGoWithTheirLink()
    {
        using var store = Open();
        var task = Samples.AddTask(store);
        store.SaveQuestion(new(Guid.NewGuid(), task.Links[0].Id, new(QuestionKind.EditedAndDeleted, "f", null, new("f", false, 5, Samples.Noon)), Samples.Noon));

        store.SaveTask(task with { Name = "Letters" });
        Assert.Single(store.GetQuestions());

        store.SaveTask(task with { Links = [task.Links[0] with { Id = Guid.NewGuid() }] });
        Assert.Empty(store.GetQuestions());
    }

    /// <summary>R-HLT-001.C6: neither a restart nor a change of the task makes BackSync forget that it has told the user.</summary>
    [Fact]
    public void TheTimeOfTheLastReminderIsRemembered()
    {
        SyncTask task;
        using (var store = Open())
        {
            task = Samples.AddTask(store);
            store.SetReminded(task.Links[0].Id, Samples.Noon);
            store.SaveTask(task with { Links = [task.Links[0] with { CreatedUtc = Samples.Noon }] });
        }

        using var again = Open();
        var saved = again.GetTasks()[0].Links[0];
        Assert.Equal(Samples.Noon, saved.LastRemindedUtc);
        Assert.Equal(task.Links[0].CreatedUtc, saved.CreatedUtc);
    }

    [Fact]
    public void ARunWithoutAnEndReadsAsStopped()
    {
        Guid link;
        using (var store = Open())
        {
            link = Samples.AddTask(store).Links[0].Id;
            store.StartRun(Guid.NewGuid(), link, Samples.Noon);
        }

        using var again = Open();
        var run = again.GetLastRun(link);
        Assert.Equal((RunOutcome.Stopped, null), (run!.Outcome, run.EndedUtc));
    }

    [Fact]
    public void ChangingATaskKeepsTheBaselineAndTimesOfItsLinksAndForgetsARemovedLink()
    {
        using var store = Open();
        var task = Samples.AddTask(store);
        var link = task.Links[0];
        var run = Guid.NewGuid();
        store.SaveBaseline(link.Id, [Samples.Entry("a.txt")]);
        store.StartRun(run, link.Id, Samples.Noon);
        store.FinishRun(run, Samples.Noon, new RunResult(RunOutcome.Complete, 1, 0, []));

        store.SaveTask(task with { Name = "Letters" });
        var saved = Assert.Single(store.GetTasks());
        Assert.Equal("Letters", saved.Name);
        Assert.Equal(Samples.Noon, saved.Links[0].LastSuccessUtc);
        Assert.Single(store.GetBaseline(link.Id));

        store.SaveTask(task with { Links = [link with { Id = Guid.NewGuid() }] });
        Assert.Empty(store.GetBaseline(link.Id));
        Assert.Null(store.GetLastRun(link.Id));
    }

    /// <summary>R-SYN-002.C9: what was agreed on with one folder is not believed of another.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChoosingAnotherPlaceForgetsWhatWasAgreedOn(bool isSource)
    {
        using var store = Open();
        var task = Samples.AddTask(store);
        var link = task.Links[0];
        store.SaveBaseline(link.Id, [Samples.Entry("a.txt")]);
        var other = new Place(Guid.NewGuid(), "Other", PlaceKind.Computer, @"D:\Other", Samples.Noon);
        store.SavePlace(other);

        store.SaveTask(isSource ? task with { SourceId = other.Id } : task with { Links = [link with { DestinationId = other.Id }] });

        Assert.Empty(store.GetBaseline(link.Id));
    }

    /// <summary>R-BAK-001.C7: the first run into another folder asks again, whoever changes the task and whatever they pass.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALinkToAnotherPlaceStartsAgain(bool isSource)
    {
        using var store = Open();
        var task = Samples.AddTask(store);
        var link = task.Links[0] with { Matched = true };
        store.SaveTask(task = task with { Links = [link] });
        var run = Guid.NewGuid();
        store.StartRun(run, link.Id, Samples.Noon);
        store.FinishRun(run, Samples.Noon, new RunResult(RunOutcome.Complete, 1, 0, []));
        Assert.True(store.GetTasks()[0].Links[0].Matched);
        var other = new Place(Guid.NewGuid(), "Other", PlaceKind.Computer, @"D:\Other", Samples.Noon);
        store.SavePlace(other);

        store.SaveTask(isSource ? task with { SourceId = other.Id } : task with { Links = [link with { DestinationId = other.Id }] });

        var saved = store.GetTasks()[0].Links[0];
        Assert.False(saved.Matched);
        Assert.Null(saved.LastSuccessUtc);
        Assert.Null(store.GetLastRun(link.Id));

        // Once matched there, it stays so.
        store.SaveTask(store.GetTasks()[0] with { Links = [saved with { Matched = true }] });
        store.SaveTask(store.GetTasks()[0] with { Name = "Letters" });
        Assert.True(store.GetTasks()[0].Links[0].Matched);
    }

    // Ending the process cannot show that a commit reached the disk. This setting is what makes it do so.
    [Fact]
    public void EveryCommitIsWrittenThroughToTheDisk()
    {
        using var store = Open();
        Assert.Equal(("wal", 2L), store.Durability());
    }

    [Fact]
    public void AStoreThatCannotBeOpenedIsNotReplaced()
    {
        Directory.CreateDirectory(Database);

        var opening = SqliteStore.Open(Folder, TimeProvider.System);

        Assert.Equal((StoreState.Unavailable, null), (opening.State, opening.Store));
        Assert.NotNull(opening.Error);
        Assert.Equal([Database], Directory.GetFileSystemEntries(Folder));
    }

    [Fact]
    public void AStoreInUseByAnotherProgramIsNotTakenForDamaged()
    {
        Open().Dispose();
        using var other = new SqliteConnection($"Data Source={Database};Pooling=False");
        other.Open();
        using var command = other.CreateCommand();
        command.CommandText = "PRAGMA locking_mode = EXCLUSIVE; BEGIN EXCLUSIVE; CREATE TABLE x (y); COMMIT;";
        command.ExecuteNonQuery();

        var opening = SqliteStore.Open(Folder, TimeProvider.System);

        Assert.Equal(StoreState.Unavailable, opening.State);
        Assert.DoesNotContain(Directory.GetFiles(Folder), f => f.Contains("damaged", StringComparison.Ordinal));
    }

    /// <summary>R-UI-001.C6: a place of a refused start leaves nothing behind.</summary>
    [Fact]
    public void AForgottenPlaceIsGoneAfterARestart()
    {
        var (kept, gone) = (Place("Kept"), Place("Gone"));
        using (var store = Open())
        {
            store.SavePlace(kept);
            store.SavePlace(gone);
            store.RemovePlace(gone.Id);
        }

        using var again = Open();
        Assert.Equal(kept, Assert.Single(again.GetPlaces()));

        static Place Place(string name) => new(Guid.NewGuid(), name, PlaceKind.Computer, @"C:\" + name, Samples.Noon, HasMarker: true);
    }

    private SqliteStore Open()
    {
        var opening = SqliteStore.Open(Folder, TimeProvider.System);
        Assert.Equal(StoreState.Ready, opening.State);
        return (SqliteStore)opening.Store!;
    }
}
