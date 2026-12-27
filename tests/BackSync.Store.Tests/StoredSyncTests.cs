using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>A two-way run with the real store, scanner and folders.</summary>
public sealed class StoredSyncTests : TempFolder
{
    /// <summary>R-SYN-001.V1 after a restart: names with capitals and accents, and exact times, come back from the store.</summary>
    [Fact]
    public void WhatWasAgreedIsKnownAfterARestart()
    {
        var a = Directory.CreateDirectory(Path.Combine(Folder, "A")).FullName;
        var b = Directory.CreateDirectory(Path.Combine(Folder, "B")).FullName;
        Directory.CreateDirectory(Path.Combine(a, "Été"));
        File.WriteAllText(Path.Combine(a, "Été", "Notes.txt"), "a");
        File.WriteAllText(Path.Combine(b, "b.txt"), "b");
        File.WriteAllText(Path.Combine(a, "both"), "same");
        File.WriteAllText(Path.Combine(b, "both"), "same");
        Guid link;
        var isMatched = false;
        using (var store = Open())
        {
            link = Samples.AddTask(store).Links[0].Id;
            var shown = Run(store).Comparison!;
            Assert.Equal((1, 1, 1), (shown.Same.Count, shown.OnlyOnA.Count, shown.OnlyOnB.Count));
            var result = Run(store, new MatchAnswer(MatchChoice.Newer, shown));
            Assert.Equal((RunOutcome.Complete, 2), (result.Outcome, result.Copied));
        }

        using var again = Open();
        var plan = SyncPlanner.Plan(new FolderScanner().Scan(a, default), new FolderScanner().Scan(b, default), again.GetBaseline(link));
        Assert.Empty(plan.Steps);
        Assert.Empty(plan.Agreed);

        File.Delete(Path.Combine(b, "Été", "Notes.txt"));
        Directory.Delete(Path.Combine(b, "Été"));
        Assert.Equal(RunOutcome.Complete, Run(again).Outcome);
        Assert.Equal(["", "b.txt", "both"], again.GetBaseline(link).Select(e => e.Path));
        Assert.False(Directory.Exists(Path.Combine(a, "Été")));

        RunResult Run(IStore store, MatchAnswer? answer = null) => new SyncEngine(new FolderScanner(), new FileMover(), new NoRoomKnown())
            .RunSync(a, b, store, link, new SetAsideRule(link, "Papers", Samples.Noon, 30), new SyncMatch(isMatched, "B", answer, done => isMatched = done), null, null, default);
    }

    /// <summary>R-SAF-001.TC-1 and TC-2: a question and its answer outlive a restart, and what was not chosen can be brought back.</summary>
    [Fact]
    public void AQuestionIsAskedAndAnsweredAcrossRestarts()
    {
        var a = Directory.CreateDirectory(Path.Combine(Folder, "A")).FullName;
        var b = Directory.CreateDirectory(Path.Combine(Folder, "B")).FullName;
        File.WriteAllText(Path.Combine(a, "Budget.txt"), "mine");
        File.WriteAllText(Path.Combine(b, "Budget.txt"), "yours, longer");
        Guid link;
        using (var store = Open())
        {
            link = Samples.AddTask(store).Links[0].Id;
            store.SaveBaseline(link, [new("", true, 0, DateTime.UnixEpoch, 0, DateTime.UnixEpoch)]);
            Run(store);
        }

        for (var n = 0; n < 5; n++)
        {
            using var store = Open();
            Run(store);
            Assert.Equal(("mine", "yours, longer"), (File.ReadAllText(Path.Combine(a, "Budget.txt")), File.ReadAllText(Path.Combine(b, "Budget.txt"))));
        }

        using (var store = Open())
        {
            Assert.True(store.AnswerQuestion(Assert.Single(store.GetQuestions()).Id, FileAnswer.First));
        }

        using var last = Open();
        Assert.Equal(RunOutcome.Complete, Run(last).Outcome);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(b, "Budget.txt")));
        Assert.Empty(last.GetQuestions());
        Assert.Equal("Budget.txt", Assert.Single(new FileMover().SetAside.List(b)).Path);

        RunResult Run(IStore store) => new SyncEngine(new FolderScanner(), new FileMover(), new NoRoomKnown())
            .RunSync(a, b, store, link, new SetAsideRule(link, "Papers", Samples.Noon, 0), new SyncMatch(true, "B", null, _ => { }), null, null, default);
    }

    private IStore Open() => SqliteStore.Open(Path.Combine(Folder, "data"), TimeProvider.System).Store!;

    private sealed class NoRoomKnown : IDriveRoom
    {
        public DriveRoom? RoomOn(string folder) => null;

        public string? FormatOf(string folder) => null;
    }
}
