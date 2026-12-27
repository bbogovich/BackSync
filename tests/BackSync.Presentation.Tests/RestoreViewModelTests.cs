using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-REST-01: what was deleted or changed since a checkpoint (R-RST-001).</summary>
public partial class RestoreViewModelTests
{
    private static readonly DateTime Then = new(2026, 12, 1, 20, 15, 0, DateTimeKind.Utc);
    private readonly FakeTime _time = new(TaskCardTests.Now);
    private readonly TaskCardTests.BackupFacts _facts;
    private readonly TaskCard _card;
    private readonly List<TaskCheckpoint> _saved;
    private readonly List<string> _opened = [];
    private IReadOnlyList<string> _away = [];
    private bool _opens = true;
    private CompareFiles _compare;

    public RestoreViewModelTests()
    {
        _facts = new(_time);
        _card = CardOf(_facts);
        _saved = [SavedAt(Then), SavedAt(Then.AddDays(-7))];
        _compare = Results(
            File("Lake/b.jpg", FileChange.Deleted), File("Lake/A.jpg", FileChange.Deleted), File("Lists/Prints.docx", FileChange.Changed),
            File("same.txt", FileChange.Same));
    }

    /// <summary>TC-1 (C1, C2), E3, E4: deleted files come first, each list has its number, and a row tells then and now.</summary>
    [Fact]
    public async Task DeletedAndChangedFilesAreListedApart()
    {
        using var page = await Open();

        Assert.Equal(["Deleted (2)", "Changed (1)", "All files (4)"], page.Filters.Items.Select(f => f.Text));
        Assert.Equal([@"Lake\A.jpg", @"Lake\b.jpg"], page.Rows.Select(r => r.Path));
        Assert.All(page.Rows, r => Assert.Equal(("Deleted", "—"), (r.What, r.Now)));
        Assert.StartsWith("Deleted: 2. Changed: 1.", page.Status, StringComparison.Ordinal);

        page.Filters.Choose(RestoreFilter.Changed);
        var changed = Assert.Single(page.Rows);
        Assert.Equal("Changed", changed.What);
        Assert.NotEqual(changed.Then, changed.Now);
        Assert.Contains("2026", changed.Then, StringComparison.Ordinal);
        Assert.Contains(changed.Path, changed.Announcement, StringComparison.Ordinal);

        page.Filters.Choose(RestoreFilter.All);
        Assert.Equal(4, page.Rows.Count);
        Assert.Null(page.Note);
        Assert.Null(page.Problem);
    }

    /// <summary>TC-2 (C4): part of a name or folder, as it is shown, in upper or lower case.</summary>
    [Theory]
    [InlineData("a.JPG", 1)]
    [InlineData(@"lake\", 2)]
    [InlineData(" LAKE/b ", 1)]
    [InlineData("prints", 0)]
    public async Task NamesAreSearched(string typed, int found)
    {
        using var page = await Open();

        page.Search = typed;

        Assert.Equal(found, page.Rows.Count);
        Assert.Equal(found == 0, page.NoRows?.Contains(typed.Trim(), StringComparison.Ordinal) == true);
        page.Search = "";
        Assert.Equal(2, page.Rows.Count);
    }

    /// <summary>TC-1 (C3): what could not be looked at is neither deleted nor as it was, and it says why.</summary>
    [Fact]
    public async Task WhatIsNotKnownIsSaid()
    {
        _compare = Results(
            File("in/one", FileChange.Unknown, SkipReason.Unreadable), File("two", FileChange.Unknown, SkipReason.OnlineOnly), File("same", FileChange.Same));
        using var page = await Open();

        Assert.Empty(page.Rows);
        Assert.Equal(Texts.RestoreNoDeleted, page.NoRows);
        Assert.Contains("could not compare everything", page.Status, StringComparison.Ordinal);
        Assert.StartsWith("2 files could not be compared", page.Note, StringComparison.Ordinal);
        page.Filters.Choose(RestoreFilter.All);
        Assert.Contains(page.Rows, r => r.What == $"Not known. {Texts.SkipOnlineOnly}" && r.Now == "Not known");
    }

    /// <summary>What the checkpoint lacks, and drives with others, are named.</summary>
    [Fact]
    public async Task WhatTheCheckpointsLackIsSaid()
    {
        _away = ["Travel drive"];
        _compare = (c, _, _, _) => new(c, ComparisonState.Complete, [File("a", FileChange.Same)], [new("locked", SkipReason.InUse)]);
        using var page = await Open();

        Assert.Contains("1 item is not in this checkpoint", page.Note, StringComparison.Ordinal);
        Assert.Contains("Travel drive", page.Note, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NothingChangedIsSaid() // S3
    {
        _compare = Results(File("a", FileChange.Same));
        using var page = await Open();

        Assert.StartsWith("Everything is as it was on", page.Status, StringComparison.Ordinal);
    }

    /// <summary>S1: without a checkpoint one can be saved; without a task for them, one can be set up.</summary>
    [Fact]
    public async Task WithoutACheckpointOneIsOffered()
    {
        _saved.Clear();
        using (var page = await Open())
        {
            Assert.Equal((true, false, Texts.SaveOneNow), (page.IsEmpty, page.HasCheckpoints, page.SaveText));
            Assert.Same(_card.UpdateCommand, page.SaveCommand);
            Assert.False(page.OpenCommand.CanExecute(null));
        }

        _away = ["Travel drive"];
        using (var page = await Open())
        {
            Assert.False(page.IsEmpty); // there may be some
            Assert.Contains("Travel drive", page.Note, StringComparison.Ordinal);
        }

        var setUp = _card.StopCommand; // any
        using var none = TaskCardTests.WithoutContext(() => new RestoreViewModel([], setUp));
        Assert.Equal((true, Texts.PurposeCheckpoint), (none.IsEmpty, none.SaveText));
        Assert.Same(setUp, none.SaveCommand);
    }

    /// <summary>The first checkpoint appears by itself once it is saved.</summary>
    [Fact]
    public async Task ACheckpointThatWasJustSavedIsCompared()
    {
        _saved.Clear();
        using var page = await Open();
        _saved.Add(SavedAt(Then));

        await _card.UpdateAsync();
        await page.Working;

        Assert.False(page.IsEmpty);
        Assert.Equal(2, page.Rows.Count);
    }

    /// <summary>When it could not be compared, nothing is called deleted, and the old versions can still be opened.</summary>
    [Theory]
    [InlineData(ComparisonState.OriginalAway, "cannot reach")]
    [InlineData(ComparisonState.Stopped, "was stopped")]
    public async Task AComparisonThatDidNotEndIsTold(ComparisonState state, string told)
    {
        _compare = (c, _, _, _) => new(c, state, [File("a", FileChange.Unknown), File("b", FileChange.Unknown)], []);
        using var page = await Open();

        Assert.Contains(told, page.Problem, StringComparison.Ordinal);
        Assert.Null(page.Status);
        Assert.Equal((RestoreFilter.All, 2), (page.Filters.Chosen!.Value, page.Rows.Count));
        page.Selected = page.Rows[0];
        Assert.True(page.OpenCommand.CanExecute(null));

        _compare = Results(File("a", FileChange.Deleted));
        await page.CompareAgainAsync();
        Assert.Null(page.Problem);
        Assert.Equal("Deleted (1)", page.Filters.Items[0].Text);
    }

    [Theory]
    [InlineData(ComparisonState.CheckpointAway, "is away")]
    [InlineData(ComparisonState.ListUnreadable, "missing or damaged")]
    public async Task ACheckpointThatCannotBeReadIsTold(ComparisonState state, string told)
    {
        _compare = (c, _, _, _) => new(c, state, [], []);
        using var page = await Open();

        Assert.Contains(told, page.Problem, StringComparison.Ordinal);
        Assert.Empty(page.Rows);
    }

    [Fact]
    public async Task AFailureIsNotAnEmptyList()
    {
        _compare = (_, _, _, _) => throw new InvalidOperationException();
        using var page = await Open();

        Assert.NotNull(page.Problem);
        Assert.Null(page.Status);
        Assert.False(page.IsComparing);
    }

    /// <summary>S2, C6: what size and time tell is shown while the other files are still read; these take their place in the list.</summary>
    [Fact]
    public async Task TheListFillsWhileFilesAreRead()
    {
        using var isListed = new ManualResetEventSlim();
        using var goOn = new ManualResetEventSlim();
        FileSinceCheckpoint[] files = [File("a", FileChange.Changed), File("b", FileChange.ToBeRead), File("c", FileChange.Changed)];
        _compare = (c, listed, read, stop) =>
        {
            listed!(new(c, ComparisonState.Complete, [.. files], []));
            isListed.Set();
            goOn.Wait(TimeSpan.FromSeconds(30), stop);
            files[1] = files[1] with { Change = FileChange.Changed };
            read!(1, files[1]);
            return new(c, ComparisonState.Complete, files, []);
        };
        using var page = Make();
        await Task.Run(() => isListed.Wait(TimeSpan.FromSeconds(30)));
        page.Filters.Choose(RestoreFilter.Changed);
        var list = page.Rows;
        Assert.Equal((true, "a c"), (page.IsComparing, Names(page)));
        Assert.StartsWith("1 file still to read", page.Status, StringComparison.Ordinal);
        Assert.False(page.AgainCommand.CanExecute(null));

        goOn.Set();
        await page.Working;

        Assert.Same(list, page.Rows); // it does not jump
        Assert.Equal((false, "a b c"), (page.IsComparing, Names(page)));
    }

    /// <summary>Another checkpoint, or leaving the page, ends the comparison; its results are not shown any more.</summary>
    [Fact]
    public async Task AComparisonEndsWhenAnotherIsChosen()
    {
        using var hasBegun = new ManualResetEventSlim();
        CancellationToken first = default;
        _compare = (c, listed, read, stop) =>
        {
            if (c == _saved[0])
            {
                first = stop;
                hasBegun.Set();
                stop.WaitHandle.WaitOne(TimeSpan.FromSeconds(30));
                listed!(new(c, ComparisonState.Complete, [File("old", FileChange.Deleted)], []));
                stop.ThrowIfCancellationRequested();
            }

            return Results(File("new", FileChange.Deleted))(c, listed, read, stop);
        };
        using var page = Make();
        await Task.Run(() => hasBegun.Wait(TimeSpan.FromSeconds(30)));
        var before = page.Working;

        page.Checkpoints.Choose(_saved[1]);
        await page.Working;
        await before;

        Assert.True(first.IsCancellationRequested);
        Assert.Equal((false, "new"), (page.IsComparing, Names(page)));
        Assert.Null(page.Problem);
    }

    [Fact]
    public async Task LeavingThePageEndsTheComparison()
    {
        using var hasBegun = new ManualResetEventSlim();
        _compare = (_, _, _, stop) =>
        {
            hasBegun.Set();
            Assert.True(stop.WaitHandle.WaitOne(TimeSpan.FromSeconds(30)));
            throw new OperationCanceledException(stop);
        };
        var page = Make();
        await Task.Run(() => hasBegun.Wait(TimeSpan.FromSeconds(30)));

        page.Dispose();
        await page.Working;

        Assert.Null(page.Problem);
    }

    /// <summary>TC-2 (C5): the version of the chosen checkpoint opens; a failure is told.</summary>
    [Fact]
    public async Task AnOldVersionOpens()
    {
        using var page = await Open();
        Assert.False(page.OpenCommand.CanExecute(null));
        page.Selected = page.Rows[1];
        Assert.True(page.OpenCommand.CanExecute(null));

        await page.OpenAsync();
        Assert.Equal([$"{_saved[0].Checkpoint.Id} Lake/b.jpg"], _opened);
        Assert.Null(page.Problem);

        _opens = false;
        await page.OpenAsync();
        Assert.NotNull(page.Problem);
    }

    /// <summary>I1: from the page of a task its checkpoint is chosen already, also when it is of another folder.</summary>
    [Fact]
    public async Task ItBeginsWithTheCheckpointThatWasChosen()
    {
        var facts = new TaskCardTests.BackupFacts(_time, "/other");
        var other = SavedAt(Then) with { LinkId = facts.Id };
        var chosen = SavedAt(Then.AddDays(-30)) with { LinkId = facts.Id };
        using var page = TaskCardTests.WithoutContext(() => new RestoreViewModel(
            [Source(_card, () => [.. _saved]), Source(CardOf(facts), () => [other, chosen])], null, chosen));
        await page.Working;

        Assert.Equal(chosen, page.Checkpoints.Chosen!.Value);
        Assert.Equal(2, page.Folders.Items.Select(f => f.Text).Distinct().Count()); // the same folder twice is told apart
    }

    /// <summary>C6: many thousands of rows are filtered and searched at once.</summary>
    [Fact]
    public async Task ALongListStaysUsable()
    {
        _compare = Results([.. Enumerable.Range(0, 50_000).Select(i => File($"Folder {i % 500}/IMG_{i}.jpg", i % 2 == 0 ? FileChange.Deleted : FileChange.Same))]);
        using var page = await Open();
        Assert.Equal(25_000, page.Rows.Count);
        var start = Environment.TickCount64;

        page.Search = "img_4999";
        page.Filters.Choose(RestoreFilter.All);

        Assert.Equal(11, page.Rows.Count);
        Assert.InRange(Environment.TickCount64 - start, 0, 2000);
    }

    /// <summary>I1: Home leads to the page, and a task for checkpoints that is set up from it can be chosen there.</summary>
    [Fact]
    public void HomeOpensThePage()
    {
        List<TaskCheckpoint?> asked = [];
        using var home = TaskCardTests.WithoutContext(() => new HomeViewModel(
            [], _time, addTask: _ => { }, restoreOf: chosen =>
            {
                asked.Add(chosen);
                return new RestoreViewModel([]);
            }));
        home.RestoreCommand.Execute(null);
        var page = Assert.IsType<RestoreViewModel>(home.Page);

        home.Add(_card);
        Assert.NotSame(page, home.Page);
        home.OpenRestore(_saved[1]);
        Assert.Equal([null, null, _saved[1]], asked);
        home.BackCommand.Execute(null);
        Assert.Null(home.Page);

        using var without = TaskCardTests.WithoutContext(() => new HomeViewModel([], _time));
        Assert.False(without.RestoreCommand.CanExecute(null));
    }

    private static string Names(RestoreViewModel page) => string.Join(' ', page.Rows.Select(r => r.Path));

    private static CompareFiles Results(params FileSinceCheckpoint[] files) => (checkpoint, listed, _, _) =>
    {
        var result = new CheckpointComparison(checkpoint, ComparisonState.Complete, files, []);
        listed?.Invoke(result);
        return result;
    };

    private static FileSinceCheckpoint File(string path, FileChange change, SkipReason? reason = null) => new(
        new CheckpointFile(path, 4096, Then, "00"), change,
        change is FileChange.Deleted or FileChange.Unknown ? null : new FileEntry(path, false, 9000, Then.AddDays(3)), reason);

    private TaskCheckpoint SavedAt(DateTime utc) => new(
        _facts.Id, "/backup", "/backup/saved", new(Guid.NewGuid(), Guid.Empty, "Photos", utc, "saved", 4, 4096, 0));

    private TaskCard CardOf(TaskCardTests.BackupFacts facts) => TaskCardTests.WithoutContext(() => new TaskCard(
        facts.Record((_, _) => TaskCardTests.Clean), look => [facts.Read(look)], "/photos", "/backup", _time,
        setup: new CardSetup(facts == _facts ? "Photos" : "Others", TaskPurpose.Checkpoint, 30)));

    private CheckpointSource Source(TaskCard card, Func<IReadOnlyList<TaskCheckpoint>> list) => new(
        card, "/photos", list, () => _away, (c, listed, read, stop) => _compare(c, listed, read, stop), (c, path, _) =>
        {
            _opened.Add($"{c.Checkpoint.Id} {path}");
            return _opens;
        });

    private RestoreViewModel Make() => TaskCardTests.WithoutContext(() => new RestoreViewModel([Source(_card, () => [.. _saved])]));

    private async Task<RestoreViewModel> Open()
    {
        var page = Make();
        await page.Working;
        return page;
    }
}
