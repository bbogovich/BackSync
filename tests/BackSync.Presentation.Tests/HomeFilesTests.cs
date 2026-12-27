using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-HOME-01.S4 and R-UI-002.C4: files with two versions on Home, and the way from there to their dialog.</summary>
public class HomeFilesTests
{
    private static readonly Guid SyncLink = Guid.NewGuid();
    private readonly List<WaitingFile> _files = [];
    private static readonly DateTimeOffset Now = TaskCardTests.Now;

    private SyncQuestion Wait(string path)
    {
        var modified = Now.UtcDateTime;
        var asked = new SyncQuestion(QuestionKind.TwoVersions, path, new(path, false, 1, modified), new(path, false, 2, modified));
        _files.Add(new(new(Guid.NewGuid(), SyncLink, asked, modified), "Laptop", "NAS", false, false));
        return asked;
    }

    private HomeViewModel ModelWithFiles(TaskCardTests.OneRun? run = null, TimeProvider? time = null, LargeChangeAnswers? large = null)
    {
        time ??= new FakeTime(Now);
        var backup = new TaskCardTests.BackupFacts(time);
        var source = new FileQuestionSource(
            () => [.. _files.Select(f => f.Question.Asked.Path)], () => [.. _files],
            (id, _) => _files.RemoveAll(f => f.Question.Id == id) == 1, (_, _) => true);
        return TaskCardTests.WithoutContext(() =>
        {
            var notifier = new Notifier(time);
            var card = new TaskCard(
                backup.Record(run ?? ((_, _) => TaskCardTests.Clean)), look => [backup.Read(look)], "/original", "/backup", time, notifier: notifier, large: large);
            return new HomeViewModel([card], time, null, notifier, source);
        });
    }

    [Fact]
    public void FilesThatWaitAreInTheAttentionBar()
    {
        using var none = ModelWithFiles();
        Assert.Equal((null, null, false), (none.Notice, none.QuestionText, none.OpenQuestionCommand.CanExecute(null)));

        Wait("Plans/Budget.xlsx");
        using var one = ModelWithFiles();
        Assert.StartsWith("“Budget.xlsx” is not the same in both places", one.Notice, StringComparison.Ordinal);
        Assert.Equal(Texts.FilesOpen, one.QuestionText);
        Assert.True(one.OpenQuestionCommand.CanExecute(null));

        Wait("b");
        one.ReadAgain();
        Assert.StartsWith("2 files are not the same", one.Notice, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheClickOnANotificationOpensItsFile()
    {
        Wait("a");
        var second = Wait("b");
        using var model = ModelWithFiles();
        FileQuestionsViewModel? opened = null;
        model.FilesOpened += (_, e) => opened = e;

        Assert.True(await model.OpenFilesAsync(second));

        Assert.Equal(("b has two versions", "2 of 2"), (opened!.Title, opened.Position));
    }

    /// <summary>It was answered or withdrawn since the notification: there is nothing to open.</summary>
    [Fact]
    public async Task ANotificationOfBeforeOpensNothingWhenNoFileWaits()
    {
        var asked = Wait("a");
        using var model = ModelWithFiles();
        _files.Clear();
        model.FilesOpened += (_, _) => Assert.Fail();

        Assert.False(await model.OpenFilesAsync(asked));
        Assert.Null(model.Notice);
    }

    /// <summary>After an answer Home says so at once, and the same file with new versions is told at once.</summary>
    [Fact]
    public async Task AnAnsweredFileLeavesHomeAndCanBeToldAgain()
    {
        var asked = Wait("a");
        var time = new FakeTime(Now);
        var runs = 0;
        using var model = ModelWithFiles((_, _) =>
        {
            Interlocked.Increment(ref runs);
            return TaskCardTests.Clean with { Questions = [asked] };
        }, time);
        var told = TaskCardTests.Told(model.Notifier);
        await model.UpdateAllAsync();
        FileQuestionsViewModel? opened = null;
        model.FilesOpened += (_, e) => opened = e;

        // The run of the test belongs to the backup, so the question has its link here.
        _files[0] = _files[0] with { Question = _files[0].Question with { LinkId = model.Cards[0].Backups[0].Id } };
        await model.OpenFilesAsync();
        await opened!.ChooseAsync(opened.First);
        SpinWait.SpinUntil(() => runs == 2 && !model.Cards[0].IsRunning, TimeSpan.FromSeconds(10));

        Assert.Equal(2, runs); // the answer is carried out without another click
        Assert.Null(model.Notice);
        Assert.True(model.StopAndWait(TimeSpan.FromSeconds(10))); // it has told what it found
        time.Advance(Notifier.Apart);
        Assert.Equal(2, told.Count);
    }

    /// <summary>SCR-HOME-01.E1: a large change is more serious than a file.</summary>
    [Fact]
    public async Task ALargeChangeIsOpenedBeforeAFile()
    {
        var change = new LargeChange(Side.A, [.. Enumerable.Range(1, 20).Select(i => new ChangedFile(new($"{i}", false, 1, Now.UtcDateTime), null))], [], 20, 0, false);
        Wait("a");
        using var model = ModelWithFiles(
            (_, _) => new(RunOutcome.Held, 0, 0, []) { Held = new HeldChanges([], [], []), Large = [change] }, large: new((_, _) => { }, (_, _, _) => TaskCardTests.Clean));
        var opened = new List<string>();
        model.FilesOpened += (_, _) => opened.Add("file");
        model.QuestionOpened += (_, _) => opened.Add("large");

        await model.UpdateAllAsync();
        model.OpenQuestionCommand.Execute(null);

        Assert.Equal(["large"], opened);
        Assert.Equal(Texts.LargeOpen, model.QuestionText);
        Assert.Contains("“a” is not the same", model.Notice, StringComparison.Ordinal);
    }
}
