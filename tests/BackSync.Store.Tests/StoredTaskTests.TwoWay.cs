using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>A task that keeps two folders the same, with the real store, engine and folders.</summary>
public sealed partial class StoredTaskTests
{
    /// <summary>R-UI-001.C2, R-SYN-002.C1: nothing is changed before the choice, and the choice counts once.</summary>
    [Fact]
    public void TwoFoldersWithFilesAreComparedAndThenKeptTheSame()
    {
        using var store = Open();
        var task = TwoWay(store);
        Write("both.txt", "first", "second");
        Write("a.txt", "a", null);
        Write("b.txt", null, "b");

        var held = task.RunOne(null, CancellationToken.None);
        Assert.Equal((RunOutcome.Held, 1), (held.Outcome, held.Comparison!.Different.Count));
        Assert.False(File.Exists(Path.Combine(Backup, "a.txt")));

        task.Answer(task.Task.Links[0].Id, new MatchAnswer(MatchChoice.First, held.Comparison));
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(["a.txt: a", "b.txt: b", "both.txt: first"], Contents(Original));
        Assert.Equal(Contents(Original), Contents(Backup));
        Assert.True(task.Task.Links[0].Matched);

        File.Delete(Path.Combine(Backup, "a.txt"));
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(["b.txt: b", "both.txt: first"], Contents(Original));
    }

    /// <summary>R-SAF-002.C6: each side asks for itself, and the answer to one waits for the other.</summary>
    [Fact]
    public void LargeChangesOnBothSidesAreAskedAboutOneAfterTheOther()
    {
        using var store = Open();
        var task = Filled(store);
        Remove(Original, 0, 60);
        Remove(Backup, 60, 120);
        var link = task.Task.Links[0].Id;

        var held = task.RunOne(null, CancellationToken.None);
        Assert.Equal([Side.A, Side.B], held.Large.Select(l => l.Arose));
        task.Agree(link, task.Facts(look: false)[0].Large!);
        held = task.RunOne(null, CancellationToken.None);
        Assert.Equal((RunOutcome.Held, Side.B), (held.Outcome, Assert.Single(held.Large).Arose));
        Assert.Equal((140, 140), (Contents(Original).Count, Contents(Backup).Count));

        var asked = task.Facts(look: false)[0].Large!;
        Assert.Equal(Side.B, asked.Arose);
        task.Agree(link, asked);
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal((80, 80), (Contents(Original).Count, Contents(Backup).Count));
    }

    /// <summary>R-SAF-002.C8: the hourly look withdraws the question when the files are back.</summary>
    [Fact]
    public void TheLookWithdrawsTheQuestionOfATwoWayTaskToo()
    {
        using var store = Open();
        var task = Filled(store);
        Remove(Backup, 0, 60);
        Assert.Equal(RunOutcome.Held, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(60, task.Facts(look: true)[0].Large!.Files.Count);

        foreach (var n in Enumerable.Range(0, 60))
        {
            Copy(n);
        }

        Assert.False(task.Facts(look: true)[0].IsLargeHeld);
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(200, Contents(Original).Count);

        void Copy(int n)
        {
            var (from, to) = (Path.Combine(Original, $"{n:000}.txt"), Path.Combine(Backup, $"{n:000}.txt"));
            File.Copy(from, to);
            File.SetLastWriteTimeUtc(to, File.GetLastWriteTimeUtc(from));
        }
    }

    /// <summary>R-SAF-002.C7: "Put them back" brings the files to the side where they are gone.</summary>
    [Fact]
    public void PutBackWorksTowardsTheSecondFolder()
    {
        using var store = Open();
        var task = Filled(store);
        Remove(Backup, 0, 60);
        _ = task.RunOne(null, CancellationToken.None);

        var asked = task.Facts(look: false)[0];
        Assert.Equal(60, task.PutBack(asked.LinkId, asked.Large!, CancellationToken.None).Copied);
        Assert.Equal((200, 200), (Contents(Original).Count, Contents(Backup).Count));
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
    }

    /// <summary>R-SAF-001: a file with two versions needs the user until the answer has been carried out.</summary>
    [Fact]
    public void AnOpenQuestionNeedsTheUser()
    {
        using var store = Open();
        var task = TwoWay(store);
        Write("a.txt", "a", null);
        _ = task.RunOne(null, CancellationToken.None);
        Write("a.txt", "one", "the other");

        Assert.Single(task.RunOne(null, CancellationToken.None).Questions);
        Assert.Equal(LinkStatus.NeedsYou, LinkHealth.StatusOf(task.FactsOne(look: false), DateTime.UtcNow));

        var question = Assert.Single(store.GetQuestions());
        Assert.True(store.AnswerQuestion(question.Id, FileAnswer.First));
        _ = task.RunOne(null, CancellationToken.None);
        Assert.Equal(0, task.FactsOne(look: false).OpenQuestions);
        Assert.Equal(["a.txt: one"], Contents(Backup));
    }

    /// <summary>R-SAF-004.C5: files set aside expire on both sides.</summary>
    [Fact]
    public void WhatWasSetAsideExpiresInBothFolders()
    {
        using var store = Open();
        var (time, mover) = (new Clock(), new FileMover());
        var task = Create(store, Original, Backup, time, mover, purpose: TaskPurpose.Same);
        Write("a.txt", "a", null);
        Write("b.txt", "b", null);
        _ = task.RunOne(null, CancellationToken.None);
        File.Delete(Path.Combine(Original, "a.txt"));
        File.Delete(Path.Combine(Backup, "b.txt"));
        _ = task.RunOne(null, CancellationToken.None);
        Assert.Equal((1, 1), (mover.SetAside.List(Original).Count, mover.SetAside.List(Backup).Count));

        time.Now = time.Now.AddDays(31);
        task.DeleteExpired();

        Assert.Equal((0, 0), (mover.SetAside.List(Original).Count, mover.SetAside.List(Backup).Count));
    }

    /// <summary>R-SAF-001.TC-2 (C4): the version that an answer sets aside stays 30 days at least, whatever the task keeps.</summary>
    [Theory]
    [InlineData(FileAnswer.First, 7, 30)]
    [InlineData(FileAnswer.Second, 7, 30)]
    [InlineData(FileAnswer.Delete, 7, 30)]
    [InlineData(FileAnswer.First, 0, 30)]
    [InlineData(FileAnswer.First, 90, 90)]
    public void WhatAnAnswerSetsAsideStaysThirtyDaysAtLeast(FileAnswer answer, int keeps, int days)
    {
        using var store = Open();
        var (time, mover) = (new Clock(), new FileMover());
        var task = Create(store, Original, Backup, time, mover, purpose: TaskPurpose.Same);
        store.SaveTask(store.GetTasks()[0] with { KeepDays = keeps });
        Write("a.txt", "a", null);
        _ = task.RunOne(null, CancellationToken.None);
        Write("a.txt", "one", "the other");
        if (answer == FileAnswer.Delete)
        {
            File.Delete(Path.Combine(Backup, "a.txt"));
        }

        _ = task.RunOne(null, CancellationToken.None);
        Assert.True(store.AnswerQuestion(Assert.Single(store.GetQuestions()).Id, answer));
        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Empty(store.GetQuestions());
        var side = answer == FileAnswer.First ? Backup : Original;
        Assert.Single(mover.SetAside.List(side));

        time.Now = time.Now.AddDays(days);
        task.DeleteExpired();
        Assert.Single(mover.SetAside.List(side));

        time.Now = time.Now.AddDays(1);
        task.DeleteExpired();
        Assert.Empty(mover.SetAside.List(side));
    }

    private StoredTask TwoWay(IStore store) => Create(store, Original, Backup, purpose: TaskPurpose.Same);

    /// <summary>200 files that are the same on both sides.</summary>
    private StoredTask Filled(IStore store)
    {
        var task = TwoWay(store);
        foreach (var n in Enumerable.Range(0, 200))
        {
            Write($"{n:000}.txt", $"{n}", null);
        }

        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        return task;
    }

    private static void Remove(string folder, int from, int to)
    {
        foreach (var n in Enumerable.Range(from, to - from))
        {
            File.Delete(Path.Combine(folder, $"{n:000}.txt"));
        }
    }

    private void Write(string name, string? inOriginal, string? inBackup)
    {
        foreach (var (folder, text) in new[] { (Original, inOriginal), (Backup, inBackup) })
        {
            if (text is not null)
            {
                File.WriteAllText(Path.Combine(folder, name), text);
            }
        }
    }
}
