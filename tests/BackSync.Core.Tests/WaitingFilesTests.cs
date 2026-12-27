namespace BackSync.Core.Tests;

/// <summary>R-SAF-001.TC-2: what the user is shown about a file in question, and which answers count.</summary>
public sealed class WaitingFilesTests : IDisposable
{
    private const string B = @"D:\Letters";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly FileEntry Mine = new("Budget.xlsx", false, 4, Noon);
    private static readonly FileEntry Yours = new("Budget.xlsx", false, 13, Noon.AddDays(1));

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly WaitingFiles _waiting;
    private readonly Guid _link = Guid.NewGuid();
    private readonly string _folder = Directory.CreateTempSubdirectory("backsync-open-").FullName;

    // A real folder, with a file for the one test that needs it.
    private string A => Path.Combine(_folder, "Letters");

    public WaitingFilesTests()
    {
        _places[A]["Budget.xlsx"] = new("mine", Noon);
        _places[B]["Budget.xlsx"] = new("yours, longer", Noon.AddDays(1));
        var registry = new PlaceRegistry(
            _store, _places, _places, new FakeLetters(),
            new DriveRegistry(_store, new FakePartitions(), _places, _places, TimeProvider.System), TimeProvider.System);
        var a = registry.Choose(A, TaskPurpose.Same, PlaceSide.Source).Place!;
        var b = registry.Choose(B, TaskPurpose.Same, PlaceSide.Destination).Place!;
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), "Letters", TaskPurpose.Same, TaskMode.OnRequest, null, 30, [], false, a.Id, [new Link(_link, b.Id, 7, Noon)]));
        _waiting = new WaitingFiles(_store, registry, _places, TimeProvider.System);
    }

    public void Dispose()
    {
        _store.Dispose();
        foreach (var file in Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_folder, true);
    }

    private OpenQuestion Ask(FileEntry? a, FileEntry? b)
    {
        var question = new OpenQuestion(
            Guid.NewGuid(), _link, new(a is null || b is null ? QuestionKind.EditedAndDeleted : QuestionKind.TwoVersions, "Budget.xlsx", a, b), Noon);
        _store.SaveQuestion(question);
        return question;
    }

    [Fact]
    public void AQuestionIsShownWithItsPlacesUntilItIsAnswered()
    {
        var question = Ask(Mine, Yours);

        Assert.Equal(new WaitingFile(question, "Letters", "Letters", false, false), Assert.Single(_waiting.Look()));

        Assert.False(_waiting.Answer(question.Id, FileAnswer.Delete)); // it does not fit
        Assert.False(_waiting.Answer(Guid.NewGuid(), FileAnswer.First));
        Assert.True(_waiting.Answer(question.Id, FileAnswer.First));
        Assert.Empty(_waiting.Look());
        Assert.Equal(FileAnswer.First, Assert.Single(_store.GetQuestions()).Answer);
    }

    /// <summary>C5: the answer to a version that is another one now is refused, and the new one is shown.</summary>
    [Fact]
    public void AnAnswerToAVersionThatHasChangedIsRefused()
    {
        var question = Ask(Mine, Yours);
        _places[B]["Budget.xlsx"] = new("changed once more", Noon.AddDays(2));

        Assert.False(_waiting.Answer(question.Id, FileAnswer.First));

        var again = Assert.Single(_waiting.Look()).Question;
        Assert.NotEqual(question.Id, again.Id);
        Assert.Equal((Mine.Size, 17, null), (again.Asked.A!.Size, again.Asked.B!.Size, again.Answer));
        Assert.True(_waiting.Answer(again.Id, FileAnswer.First));
    }

    /// <summary>A file that is there again makes two versions of a deleted one; one that seems gone is left to the next run.</summary>
    [Fact]
    public void AMissingFileIsNotTakenForDeleted()
    {
        Ask(null, Yours);
        Assert.Equal(QuestionKind.TwoVersions, Assert.Single(_waiting.Look()).Question.Asked.Kind);

        var question = Ask(Mine, Yours);
        _places[A].Remove("Budget.xlsx");
        Assert.Equal(question, Assert.Single(_waiting.Look()).Question);
    }

    /// <summary>C6: while a place is away, the answer is kept.</summary>
    [Fact]
    public void AnAnswerIsTakenWhileAPlaceIsAway()
    {
        var question = Ask(Mine, Yours);
        _places.Markers.Remove(B);

        Assert.Equal((false, true), (Assert.Single(_waiting.Look()).AwayA, Assert.Single(_waiting.Look()).AwayB));
        Assert.True(_waiting.Answer(question.Id, FileAnswer.Second));
    }

    [Fact]
    public void WhatCannotBeReachedIsNotOpened()
    {
        var question = Ask(Mine, null);
        Assert.Null(_waiting.CopyTo(_folder, question.Id, Side.B));
        Assert.Null(_waiting.CopyTo(_folder, Guid.NewGuid(), Side.A));
        _places.Markers.Remove(A);
        Assert.Null(_waiting.CopyTo(_folder, question.Id, Side.A));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }

    /// <summary>DLG-SAFE-01.E8: the sentence about the kept versions depends on the days of the task.</summary>
    [Fact]
    public void AQuestionTellsForHowLongItsTaskKeepsFiles()
    {
        Ask(Mine, Yours);
        _store.SaveTask(_store.GetTasks()[0] with { KeepDays = 0 });

        Assert.Equal(0, Assert.Single(_waiting.Look()).KeepDays);
    }

    /// <summary>DLG-SAFE-01.I2: a copy with the same name, away from the file itself.</summary>
    [Fact]
    public void AVersionIsOpenedAsACopy()
    {
        var file = Path.Combine(Directory.CreateDirectory(A).FullName, "Budget.xlsx");
        File.WriteAllText(file, "mine");
        var question = Ask(Mine, Yours);

        var copy = _waiting.CopyTo(Path.Combine(_folder, "copies"), question.Id, Side.A)!;

        Assert.Equal(("Budget.xlsx", "mine"), (Path.GetFileName(copy), File.ReadAllText(copy)));
        Assert.True(File.GetAttributes(copy).HasFlag(FileAttributes.ReadOnly));
        Assert.False(File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly));
        Assert.NotEqual(copy, _waiting.CopyTo(Path.Combine(_folder, "copies"), question.Id, Side.A));

        WaitingFiles.DeleteCopies(Path.Combine(_folder, "copies"));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(_folder, "copies")));
        Assert.True(File.Exists(file));
        WaitingFiles.DeleteCopies(Path.Combine(_folder, "never made"));
    }
}
