using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>R-SAF-001.TC-3 and DLG-SAFE-01: what the dialog about files with two versions shows and does.</summary>
public class FileQuestionsViewModelTests
{
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Link = Guid.NewGuid();

    private readonly List<WaitingFile> _waiting = [];
    private readonly List<(string Path, FileAnswer Answer)> _answers = [];
    private readonly HashSet<string> _refused = [];
    private readonly List<SyncQuestion> _settled = [];
    private bool _isFinished;

    private static FileEntry File(string path, long size = 2048, int day = 0) => new(path, false, size, Noon.AddDays(day));

    private WaitingFile Add(string path, FileEntry? a, FileEntry? b, bool awayA = false, bool awayB = false, Guid? link = null)
    {
        var kind = a is null || b is null ? QuestionKind.EditedAndDeleted : QuestionKind.TwoVersions;
        _waiting.Add(new(new(Guid.NewGuid(), link ?? Link, new(kind, path, a, b), Noon), "Laptop", "NAS", awayA, awayB));
        return _waiting[^1];
    }

    private void AddTwo(string path) => Add(path, File(path), File(path, 4096, 1));

    private FileQuestionsViewModel Open(SyncQuestion? first = null)
    {
        var source = new FileQuestionSource(() => [.. _waiting.Select(w => w.Question.Asked.Path)], () => [.. _waiting], Answer, (_, side) => side == Side.A);
        var model = new FileQuestionsViewModel(source, [.. _waiting], first, new FakeTime(Noon), q => _settled.Add(q.Asked));
        model.Finished += (_, _) => _isFinished = true;
        return model;

        bool Answer(Guid id, FileAnswer answer)
        {
            var path = _waiting.FirstOrDefault(w => w.Question.Id == id)?.Question.Asked.Path;
            if (path is null || _refused.Contains(path))
            {
                return false;
            }

            _answers.Add((path, answer));
            _waiting.RemoveAll(w => w.Question.Id == id);
            return true;
        }
    }

    /// <summary>TC-3 (C8): both versions are shown in the same way, with the same words on their buttons.</summary>
    [Fact]
    public void NeitherVersionIsRecommended()
    {
        AddTwo("Plans/Budget.xlsx");

        var model = Open();

        Assert.Equal(("Budget.xlsx has two versions", "Plans"), (model.Title, model.Folder));
        Assert.Equal(("Laptop", "NAS"), (model.First.Place, model.Second.Place));
        Assert.Equal("Keep this one", model.First.KeepText);
        Assert.Equal(model.First.KeepText, model.Second.KeepText);
        Assert.NotEqual(model.First.KeepName, model.Second.KeepName); // a screen reader says which is which
        Assert.Contains("2 KB", model.First.Details, StringComparison.Ordinal);
        Assert.Contains("4 KB", model.Second.Details, StringComparison.Ordinal);
        Assert.Equal((true, true, null, null), (model.First.CanOpen, model.Second.CanOpen, model.First.JustChanged, model.Second.JustChanged));
        Assert.True(model.CanKeepBoth);
        Assert.Equal((null, null, null), (model.Position, model.ForAllText, model.AwayText));
    }

    /// <summary>E8, R-SAF-001.C4: what is not chosen is kept for 30 days at least, and the text says so.</summary>
    [Theory]
    [InlineData(0, 30)]
    [InlineData(7, 30)]
    [InlineData(30, 30)]
    [InlineData(90, 90)]
    public void ItSaysForHowLongTheOtherVersionIsKept(int keepDays, int days)
    {
        AddTwo("a");
        _waiting[0] = _waiting[0] with { KeepDays = keepDays };

        Assert.Equal($"What you do not keep can be brought back for {days} days.", Open().KeptText);
    }

    [Theory]
    [InlineData(FileAnswer.First)]
    [InlineData(FileAnswer.Second)]
    [InlineData(FileAnswer.Both)]
    public async Task AnAnswerSettlesTheFileAndEndsTheDialog(FileAnswer answer)
    {
        AddTwo("a");
        var model = Open();

        await (answer == FileAnswer.Both ? model.KeepBothAsync() : model.ChooseAsync(answer == FileAnswer.First ? model.First : model.Second));

        Assert.Equal([("a", answer)], _answers);
        Assert.Equal("a", Assert.Single(_settled).Path);
        Assert.True(_isFinished);
    }

    /// <summary>S1: the side that has the file offers to keep it, the other one to delete it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ADeletedFileIsKeptOrDeletedOnBothSides(bool isOnA)
    {
        Add("a", isOnA ? File("a") : null, isOnA ? null : File("a"));
        var model = Open();
        var (kept, deleted) = isOnA ? (model.First, model.Second) : (model.Second, model.First);

        Assert.Equal(("a was changed and deleted", false), (model.Title, model.CanKeepBoth));
        Assert.Equal(("Keep the file", "Delete it on both sides", "Deleted", false), (kept.KeepText, deleted.KeepText, deleted.Details, deleted.CanOpen));

        await model.ChooseAsync(deleted);
        Assert.Equal([("a", FileAnswer.Delete)], _answers);

        Add("a", isOnA ? File("a") : null, isOnA ? null : File("a"));
        model = Open();
        await model.ChooseAsync(isOnA ? model.First : model.Second);
        Assert.Equal(isOnA ? FileAnswer.First : FileAnswer.Second, _answers[1].Answer);
    }

    [Fact]
    public void AFolderAndAFileCannotBothStay()
    {
        Add("a", File("a"), new FileEntry("a", true, 1024, Noon));

        var model = Open();

        Assert.False(model.CanKeepBoth);
        Assert.Equal((true, false), (model.First.CanOpen, model.Second.CanOpen));
        Assert.Contains("folder", model.Second.Details, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>S2, C5: a version that changes while it is shown is refreshed and marked, and the refused answer is not taken.</summary>
    [Fact]
    public async Task AVersionThatChangesIsShownAgain()
    {
        AddTwo("a");
        var model = Open();
        _refused.Add("a");
        _waiting.Clear();
        Add("a", File("a"), File("a", 8192, 2));

        await model.ChooseAsync(model.First);

        Assert.Empty(_answers);
        Assert.Empty(_settled);
        Assert.False(_isFinished);
        Assert.Null(model.First.JustChanged);
        Assert.Equal("This version has just changed.", model.Second.JustChanged);
        Assert.Contains("8 KB", model.Second.Details, StringComparison.Ordinal);

        await model.RefreshAsync(); // the mark stays until the user has answered
        Assert.NotNull(model.Second.JustChanged);
    }

    [Fact]
    public async Task AQuestionThatIsWithdrawnGoesAway()
    {
        AddTwo("a");
        AddTwo("b");
        var model = Open();
        _waiting.RemoveAt(0);

        await model.RefreshAsync();
        Assert.Equal(("b has two versions", null, false), (model.Title, model.Position, _isFinished));

        _waiting.Clear();
        await model.RefreshAsync();
        Assert.True(_isFinished);
    }

    /// <summary>The buttons keep the focus, and an error of a place that is slow or gone changes nothing on the screen.</summary>
    [Fact]
    public async Task LookingAgainKeepsWhatHasNotChanged()
    {
        AddTwo("a");
        var fails = false;
        var source = new FileQuestionSource(
            () => [], () => fails ? throw new IOException() : [.. _waiting], (_, _) => true, (_, _) => true);
        var model = new FileQuestionsViewModel(source, [.. _waiting]);
        var first = model.First;

        await model.RefreshAsync();
        Assert.Same(first, model.First);
        fails = true;
        await model.RefreshAsync();
        Assert.Same(first, model.First);
    }

    /// <summary>S3.</summary>
    [Fact]
    public void AnAwayPlaceIsNamed()
    {
        Add("a", File("a"), File("a", 3), awayB: true);

        var model = Open();

        Assert.StartsWith("“NAS” is away. You can decide now", model.AwayText, StringComparison.Ordinal);
        Assert.Equal((true, false), (model.First.CanOpen, model.Second.CanOpen));
    }

    /// <summary>E1: the arrows go through the files, and a notification opens the dialog at its own.</summary>
    [Fact]
    public void SeveralFilesAreGoneThrough()
    {
        AddTwo("a");
        AddTwo("b");
        AddTwo("c");
        var model = Open(_waiting[1].Question.Asked);

        Assert.Equal(("b has two versions", "2 of 3"), (model.Title, model.Position));
        model.NextCommand.Execute(null);
        Assert.Equal(("3 of 3", false), (model.Position, model.NextCommand.CanExecute(null)));
        model.PreviousCommand.Execute(null);
        model.PreviousCommand.Execute(null);
        Assert.Equal(("1 of 3", false), (model.Position, model.PreviousCommand.CanExecute(null)));
    }

    [Fact]
    public async Task WithoutForAllOnlyTheFileShownIsAnswered()
    {
        AddTwo("a");
        AddTwo("b");
        var model = Open();

        await model.ChooseAsync(model.Second);

        Assert.Equal([("a", FileAnswer.Second)], _answers);
        Assert.Equal(("b has two versions", false), (model.Title, _isFinished));
    }

    /// <summary>E7: the same answer is only given to questions of the same kind between the same two places.</summary>
    [Fact]
    public async Task ForAllAnswersTheOthersOfTheSameKind()
    {
        AddTwo("a");
        AddTwo("b");
        AddTwo("changes");
        Add("deleted", null, File("deleted"));
        Add("folder", File("folder"), new FileEntry("folder", true, 1, Noon));
        Add("elsewhere", File("elsewhere"), File("elsewhere", 1), link: Guid.NewGuid());
        _refused.Add("changes");
        var model = Open();
        Assert.Equal("Do the same for the other 2 files", model.ForAllText);
        model.ForAll = true;

        await model.ChooseAsync(model.First);

        Assert.Equal([("a", FileAnswer.First), ("b", FileAnswer.First)], _answers);
        Assert.Equal(["changes", "deleted", "folder", "elsewhere"], _waiting.Select(w => w.Question.Asked.Path));
        Assert.False(model.ForAll); // it was for that answer
        Assert.Equal("changes has two versions", model.Title);
    }

    /// <summary>To keep the files that one side deleted means the side that has each of them.</summary>
    [Fact]
    public async Task ForAllKeepsDeletedFilesWhereverTheyAre()
    {
        Add("a", null, File("a"));
        Add("b", File("b"), null);
        var model = Open();
        model.ForAll = true;

        await model.ChooseAsync(model.Second);

        Assert.Equal([("a", FileAnswer.Second), ("b", FileAnswer.First)], _answers);
    }

    /// <summary>I2: what cannot be opened is said, and nothing else happens.</summary>
    [Fact]
    public async Task AVersionThatCannotBeOpenedIsSaid()
    {
        AddTwo("a");
        var model = Open();

        await model.OpenAsync(model.First);
        Assert.Null(model.Problem);
        await model.OpenAsync(model.Second);
        Assert.Contains("NAS", model.Problem, StringComparison.Ordinal);
    }
}
