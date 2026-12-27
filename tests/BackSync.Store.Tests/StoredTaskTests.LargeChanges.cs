using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>R-SAF-002 for the backup as it is stored: several drives, a restart, the look of each hour and "Put them back".</summary>
public sealed partial class StoredTaskTests
{
    /// <summary>
    /// R-SAF-002.C2, C4 with R-BAK-002.C7: an original that was emptied but keeps its marker empties no drive, whether it
    /// is present or comes back later. One that was never matched asks its own question.
    /// </summary>
    [Fact]
    public void AnEmptiedOriginalIsHeldOnEachDriveAlsoOnOneThatComesBack()
    {
        var (partitions, first, second) = TwoDrives();
        var third = AddDrive(partitions, "Third", "P3");
        using var store = Open();
        var mover = new FileMover();
        var backup = Create(store, Original, first, mover: mover, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        _ = backup.Run(null, CancellationToken.None);
        Assert.Null(backup.AddDestination(third));
        File.WriteAllText(Path.Combine(third, A), "a");
        var away = partitions.Connected[1];
        partitions.Connected.Remove(away);

        File.Delete(Path.Combine(Original, A));
        Assert.Equal([RunOutcome.Held, RunOutcome.NotStarted, RunOutcome.Held], Outcomes(backup));

        partitions.Connected.Add(away);
        Assert.Equal([RunOutcome.Held, RunOutcome.Held, RunOutcome.Held], Outcomes(backup));
        Assert.All([first, second, third], f => Assert.Equal(["a.txt: a"], Contents(f)));
        Assert.All([first, second, third], f => Assert.Empty(mover.SetAside.List(f)));
        Assert.Equal([true, true, false], backup.Facts(look: false).Select(f => f.IsLargeHeld));
        Assert.Equal([1, 1, null], backup.Facts(look: false).Select(f => f.Large?.Files.Count));
    }

    /// <summary>R-SAF-002.C6 with R-BAK-002.C7: the answer for one drive removes nothing on another.</summary>
    [Fact]
    public void TheAnswerForOneDriveCountsForThatDriveAlone()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var mover = new FileMover();
        var backup = Create(store, Original, first, mover: mover, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        _ = backup.Run(null, CancellationToken.None);
        File.Delete(Path.Combine(Original, A));
        _ = backup.Run(null, CancellationToken.None);

        var asked = backup.Facts(look: false)[0];
        backup.Agree(asked.LinkId, asked.Large!);

        Assert.Equal([RunOutcome.Complete, RunOutcome.Held], Outcomes(backup));
        Assert.Empty(Contents(first));
        Assert.Equal(A, Assert.Single(mover.SetAside.List(first)).Path);
        Assert.Equal(["a.txt: a"], Contents(second));
        Assert.Equal([false, true], backup.Facts(look: false).Select(f => f.IsLargeHeld));
    }

    /// <summary>An answer is used up by the run that carries it out: the next large change asks again.</summary>
    [Fact]
    public void AnAnswerIsUsedOnce()
    {
        using var store = Open();
        var backup = Emptied(store, new Clock(), out var target);
        AgreeToAll(backup);
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);

        Fill(); // the very same files
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        Clear();

        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(5, Contents(target).Count);
    }

    /// <summary>An answer that a drive which went away kept from being carried out still counts when it is back.</summary>
    [Fact]
    public void AnAnswerWaitsForTheDrive()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        _ = backup.Run(null, CancellationToken.None);
        File.Delete(Path.Combine(Original, A));
        _ = backup.Run(null, CancellationToken.None);
        var asked = backup.Facts(look: false)[1];
        backup.Agree(asked.LinkId, asked.Large!);
        var away = partitions.Connected[1];
        partitions.Connected.Remove(away);

        Assert.Equal([RunOutcome.Held, RunOutcome.NotStarted], Outcomes(backup));
        partitions.Connected.Add(away);
        Assert.Equal([RunOutcome.Held, RunOutcome.Complete], Outcomes(backup));
        Assert.Empty(Contents(second));
    }

    /// <summary>
    /// R-SAF-002.C4 over a restart: the question stays, an answer that was not carried out does not count, and the look
    /// finds the numbers again.
    /// </summary>
    [Fact]
    public void AfterARestartTheQuestionIsStillOpen()
    {
        var time = new Clock();
        string target;
        using (var store = Open())
        {
            AgreeToAll(Emptied(store, time, out target));
        }

        using var again = Open();
        var backup = Create(again, Original, target, time);
        var before = Assert.Single(backup.Facts(look: false));
        Assert.Equal((true, null), (before.IsLargeHeld, before.Large));

        var seen = Assert.Single(backup.Facts(look: true));
        Assert.Equal((true, 5, true), (seen.IsLargeHeld, seen.Large?.Files.Count ?? 0, seen.Large?.IsEmpty));
        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(5, Contents(target).Count);
    }

    /// <summary>
    /// A file saved in the emptied folder brings the numbers below both limits. The rest goes on waiting, after more than
    /// an hour and a restart too.
    /// </summary>
    [Fact]
    public void WhatWaitsGoesOnWaitingBelowTheLimits()
    {
        var time = new Clock();
        string target;
        using (var store = Open())
        {
            var held = Emptied(store, time, out target);
            Write("b.txt", "new");
            Assert.Equal(RunOutcome.Held, held.RunOne(null, CancellationToken.None).Outcome);
        }

        time.Now += TimeSpan.FromHours(5);
        using var again = Open();
        Assert.Equal(RunOutcome.Held, Create(again, Original, target, time).RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(5, Contents(target).Count);
    }

    /// <summary>TC-3 (C8): the files are back, so the look withdraws the question without a run.</summary>
    [Fact]
    public void TheLookWithdrawsAQuestionThatHasGone()
    {
        using var store = Open();
        var backup = Emptied(store, new Clock(), out var target);
        Assert.True(Assert.Single(backup.Facts(look: true)).IsLargeHeld);

        Fill();
        Assert.True(Assert.Single(backup.Facts(look: false)).IsLargeHeld);
        var facts = Assert.Single(backup.Facts(look: true));

        Assert.Equal((false, null, null), (facts.IsLargeHeld, facts.Large, facts.Facts.LastRun));
        Assert.Empty(store.GetWaiting(facts.LinkId));
        Assert.Equal(5, Contents(target).Count);
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
    }

    /// <summary>A look that cannot see one of the folders withdraws nothing.</summary>
    [Fact]
    public void TheLookWithdrawsNothingWhileTheDriveIsAway()
    {
        var (partitions, first, _) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Write(A, "a");
        _ = backup.Run(null, CancellationToken.None);
        File.Delete(Path.Combine(Original, A));
        _ = backup.Run(null, CancellationToken.None);

        Write(A, "a");
        partitions.Connected.Clear();
        Assert.True(Assert.Single(backup.Facts(look: true)).IsLargeHeld);
    }

    /// <summary>R-SAF-002.C7: the files are back in the original, and the task goes on without a question.</summary>
    [Fact]
    public void PutBackBringsTheFilesBackAndTheTaskGoesOn()
    {
        using var store = Open();
        var backup = Emptied(store, new Clock(), out var target);
        var asked = Assert.Single(backup.Facts(look: false));

        var result = backup.PutBack(asked.LinkId, asked.Large!, CancellationToken.None);

        Assert.Equal((RunOutcome.Complete, 5), (result.Outcome, result.Copied));
        Assert.Equal(Contents(target), Contents(Original));
        Assert.Equal((RunOutcome.Complete, 0), Outcome(backup.RunOne(null, CancellationToken.None)));
        Assert.False(Assert.Single(backup.Facts(look: false)).IsLargeHeld);
    }

    /// <summary>C7 for replaced files: the present versions are set aside in the original, and deleted there when it is
    /// time: after 30 days at least, whatever the task keeps (R-SAF-001.C4, R-CPY-002.C3).</summary>
    [Theory]
    [InlineData(7, 30)]
    [InlineData(0, 30)]
    [InlineData(90, 90)]
    public void PutBackSetsThePresentVersionsAsideAndTheyExpire(int keeps, int days)
    {
        var time = new Clock();
        var mover = new FileMover();
        using var store = Open();
        var target = Path.Combine(Folder, "backup");
        var backup = Create(store, Original, target, time, mover);
        store.SaveTask(store.GetTasks()[0] with { KeepDays = keeps });
        for (var i = 0; i < 25; i++)
        {
            Write($"{i:00}.txt", "good");
        }

        _ = backup.RunOne(null, CancellationToken.None);
        for (var i = 0; i < 25; i++)
        {
            Write($"{i:00}.txt", "encrypted");
        }

        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.All(Contents(target), c => Assert.EndsWith(": good", c, StringComparison.Ordinal));
        var asked = Assert.Single(backup.Facts(look: false));
        Assert.Equal(25, backup.PutBack(asked.LinkId, asked.Large!, CancellationToken.None).Copied);

        Assert.All(Contents(Original), c => Assert.EndsWith(": good", c, StringComparison.Ordinal));
        Assert.Equal(25, mover.SetAside.List(Original).Count);
        time.Now += TimeSpan.FromDays(days);
        backup.DeleteExpired();
        Assert.Equal(25, mover.SetAside.List(Original).Count);
        time.Now += TimeSpan.FromDays(1);
        backup.DeleteExpired();
        Assert.Empty(mover.SetAside.List(Original));
        Assert.Equal(25, Contents(Original).Count);
    }

    /// <summary>"Put them back" that was stopped leaves the rest waiting, and can be done again.</summary>
    [Fact]
    public void PutBackThatIsStoppedLeavesTheRestWaiting()
    {
        using var store = Open();
        var backup = Emptied(store, new Clock(), out var target);
        var asked = Assert.Single(backup.Facts(look: false));
        using var stop = new CancellationTokenSource();
        stop.Cancel();

        Assert.Equal(RunOutcome.Stopped, backup.PutBack(asked.LinkId, asked.Large!, stop.Token).Outcome);
        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(5, Contents(target).Count);
        Assert.Equal(5, backup.PutBack(asked.LinkId, asked.Large!, CancellationToken.None).Copied);
    }

    /// <summary>An answer given before "Put them back" no longer counts.</summary>
    [Fact]
    public void PutBackTakesTheAnswerBack()
    {
        using var store = Open();
        var backup = Emptied(store, new Clock(), out var target);
        AgreeToAll(backup);
        var asked = Assert.Single(backup.Facts(look: false));
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        _ = backup.PutBack(asked.LinkId, asked.Large!, stop.Token);

        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(5, Contents(target).Count);
    }

    /// <summary>While the drive is away nothing is put back, and it says which folder is missing.</summary>
    [Fact]
    public void PutBackWithoutTheDriveChangesNothing()
    {
        var (partitions, first, _) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Write(A, "a");
        _ = backup.Run(null, CancellationToken.None);
        File.Delete(Path.Combine(Original, A));
        _ = backup.Run(null, CancellationToken.None);
        var asked = Assert.Single(backup.Facts(look: false));
        partitions.Connected.Clear();

        var result = backup.PutBack(asked.LinkId, asked.Large!, CancellationToken.None);

        Assert.Equal(RunOutcome.NotStarted, result.Outcome);
        Assert.Single(result.Away);
        Assert.Empty(Contents(Original));
    }

    private static IEnumerable<RunOutcome> Outcomes(StoredTask backup) =>
        backup.Run(null, CancellationToken.None).Select(r => r.Result!.Outcome);

    private static void AgreeToAll(StoredTask backup)
    {
        foreach (var facts in backup.Facts(look: false))
        {
            backup.Agree(facts.LinkId, facts.Large!);
        }
    }

    /// <summary>A backup of five files whose original was emptied, held.</summary>
    private StoredTask Emptied(IStore store, TimeProvider time, out string target)
    {
        target = Path.Combine(Folder, "backup");
        var backup = Create(store, Original, target, time);
        Fill();
        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);
        Clear();

        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        return backup;
    }

    private void Clear()
    {
        foreach (var file in Directory.GetFiles(Original, "*.txt"))
        {
            File.Delete(file);
        }
    }

    private void Fill()
    {
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            Write(name + ".txt", name);
            File.SetLastWriteTimeUtc(Path.Combine(Original, name + ".txt"), new DateTime(2026, 1, 2, 3, 4, 6, DateTimeKind.Utc));
        }
    }
}
