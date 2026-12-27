using BackSync.Core;

namespace BackSync.Presentation.Tests;

/// <content>Putting files back (R-RST-002): E1, E5, E6, S4, S5, S6 and I2.</content>
public partial class RestoreViewModelTests
{
    private readonly Restorer _restorer = new();
    private readonly List<string> _copies = [];
    private string? _picked = "/other";

    /// <summary>TC-1, E4, E5, A1: only the ticked files go back, and the number is said before and after.</summary>
    [Fact]
    public async Task TickedFilesArePutBack()
    {
        using var page = await OpenToPutBack();
        Assert.False(page.PutBackCommand.CanExecute(null));
        Assert.Null(page.TickedText);

        page.Rows[0].IsTicked = true;
        Assert.Equal("Put back 1 file", page.PutBackText);
        page.Rows[1].IsTicked = true;
        Assert.Equal("Put back 2 files", page.PutBackText);
        Assert.StartsWith("2 files are ticked", page.TickedText, StringComparison.Ordinal);
        page.Filters.Choose(RestoreFilter.Changed);
        Assert.Contains("2 of them are not in this list", page.TickedText, StringComparison.Ordinal);

        page.PutBackCommand.Execute(null);
        await page.Restoring!.Working;
        await page.Working;

        var (source, files, target) = Assert.Single(_restorer.Asked);
        Assert.Equal(_saved[0].Checkpoint, source.Checkpoint);
        Assert.Equal(["Lake/A.jpg", "Lake/b.jpg"], files.Select(f => f.Path));
        Assert.Equal(new RestoreTarget("/photos", Restorer.Original), target);
        Assert.StartsWith("2 files are back.", page.Restoring.Result, StringComparison.Ordinal);
        Assert.Null(page.Restoring.Problem);
        Assert.All(page.Rows, r => Assert.False(r.IsTicked)); // compared anew
        Assert.False(page.PutBackCommand.CanExecute(null));
    }

    /// <summary>I2.</summary>
    [Fact]
    public async Task AFolderIsTickedAsAWhole()
    {
        _compare = Results(
            File("Lake/a.jpg", FileChange.Deleted), File("Lake/2026/b.jpg", FileChange.Changed), File("Lakes.txt", FileChange.Deleted),
            File("c.txt", FileChange.Deleted));
        using var page = await OpenToPutBack();
        Assert.False(page.TickFolderCommand.CanExecute(null));

        page.Selected = page.Rows.Single(r => r.Path == @"Lake\a.jpg");
        Assert.Contains("“Lake”", page.TickFolderText, StringComparison.Ordinal);
        page.TickFolderCommand.Execute(null);
        Assert.StartsWith("2 files are ticked", page.TickedText, StringComparison.Ordinal);

        page.UntickCommand.Execute(null);
        Assert.Null(page.TickedText);
        page.Search = "c.t";
        page.TickListedCommand.Execute(null);
        Assert.Equal(["c.txt"], page.Rows.Where(r => r.IsTicked).Select(r => r.Path));
        Assert.StartsWith("1 file is ticked", page.TickedText, StringComparison.Ordinal);
    }

    /// <summary>S6, C2, C3: what was replaced can be found, and what was left as it is has its reason.</summary>
    [Fact]
    public async Task TheResultNamesWhatWasReplacedAndWhatWasLeft()
    {
        _restorer.Answer = (files, target) => new(RestoreOutcome.Done, target)
        {
            Restored = [new("Lake/A.jpg", "Lake/A.jpg", "00", "run")], AlreadyThere = 1,
            Left = [.. Enum.GetValues<RestoreReason>().Select(r => new NotRestored($"{r}/x", r))],
            MayAsk = ["Holiday"],
        };
        using var page = await OpenToPutBack();

        await PutBack(page);

        var done = page.Restoring!;
        Assert.StartsWith("1 file is back. The version it replaced is under Recently removed.", done.Result, StringComparison.Ordinal);
        Assert.Contains("1 file was there already", done.Result, StringComparison.Ordinal);
        Assert.Contains("“Holiday” will ask", done.Result, StringComparison.Ordinal);
        Assert.Equal(Enum.GetValues<RestoreReason>().Length, done.Left.Count);
        Assert.All(done.Left, l => Assert.EndsWith(".", l.Why, StringComparison.Ordinal));
        Assert.Equal(done.Left.Count, done.Left.Select(l => l.Why).Distinct().Count());
        Assert.Contains(done.Left[0].Path, done.Left[0].Announcement, StringComparison.Ordinal);
        Assert.StartsWith($"{done.Left.Count} files were not put back.", done.Problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(RestoreOutcome.Stopped)]
    [InlineData(RestoreOutcome.SourceAway)]
    [InlineData(RestoreOutcome.TargetAway)]
    [InlineData(RestoreOutcome.NoRoom)]
    [InlineData(RestoreOutcome.TargetRefused)]
    [InlineData(RestoreOutcome.DriveLetGo)]
    public async Task AnEarlyEndIsSaidWithWhatWasDone(RestoreOutcome outcome)
    {
        _restorer.Answer = (_, target) => new(outcome, target)
        {
            Restored = [new("Lake/A.jpg", "Lake/A.jpg", "00", null)], MissingBytes = 5_000_000,
        };
        using var page = await OpenToPutBack();

        await PutBack(page);

        Assert.StartsWith("1 file is back.", page.Restoring!.Result, StringComparison.Ordinal);
        Assert.NotNull(page.Restoring.Problem);
        Assert.True(page.Restoring.UndoCommand.CanExecute(null));
    }

    /// <summary>V1: undone once; what was left can be tried again.</summary>
    [Fact]
    public async Task ARestoreCanBeUndone()
    {
        using var page = await OpenToPutBack();
        var restoring = page.Restoring!;
        Assert.False(restoring.UndoCommand.CanExecute(null));
        await PutBack(page);
        _restorer.Undone = done => new(RestoreOutcome.Done, done.Folder)
        {
            Restored = [done.Restored[0]], Left = [new(done.Restored[1].Target, RestoreReason.ChangedSince)],
        };

        restoring.UndoCommand.Execute(null);
        await restoring.Working;
        Assert.Single(restoring.Left);
        Assert.StartsWith("1 file is as it was before.", restoring.Result, StringComparison.Ordinal);
        Assert.True(restoring.UndoCommand.CanExecute(null));

        _restorer.Undone = done => new(RestoreOutcome.Done, done.Folder) { Restored = done.Restored };
        restoring.UndoCommand.Execute(null);
        await restoring.Working;
        Assert.Equal([2, 1], _restorer.Undo.Select(u => u.Restored.Count));
        Assert.False(restoring.UndoCommand.CanExecute(null));
        Assert.Empty(restoring.Left);
        Assert.Null(restoring.Problem);
    }

    /// <summary>C4: another folder is not the old place, even when it is the same folder.</summary>
    [Fact]
    public async Task FilesArePutInAnotherFolder()
    {
        using var page = await OpenToPutBack();
        page.Rows[0].IsTicked = true;
        _picked = null;
        page.PutElsewhereCommand.Execute(null);
        Assert.Empty(_restorer.Asked);

        _picked = "/other";
        page.PutElsewhereCommand.Execute(null);
        await page.Restoring!.Working;

        Assert.Equal(new RestoreTarget("/other"), Assert.Single(_restorer.Asked).Target);
        Assert.StartsWith("1 file is in “/other” now.", page.Restoring.Result, StringComparison.Ordinal);
    }

    /// <summary>S4: the old place is not known to be the right one while it is away.</summary>
    [Fact]
    public async Task WhileTheOriginalIsAwayFilesOnlyGoElsewhere()
    {
        var file = File("a.txt", FileChange.Unknown);
        _compare = (c, _, _, _) => new(c, ComparisonState.OriginalAway, [file], []);
        using var page = await OpenToPutBack();

        page.Rows[0].IsTicked = true;

        Assert.False(page.PutBackCommand.CanExecute(null));
        Assert.True(page.PutElsewhereCommand.CanExecute(null));
    }

    /// <summary>S5.</summary>
    [Fact]
    public async Task ASyncedFolderSaysWhereTheFilesWillAlsoAppear()
    {
        _restorer.Also = ["the NAS"];
        using var page = await OpenToPutBack();

        page.Rows[0].IsTicked = true;

        Assert.Contains("These files will also appear in the NAS.", page.PutBackNote, StringComparison.Ordinal);
    }

    /// <summary>TC-2, C5, E1: what is found is listed without a comparison, and goes to another folder only.</summary>
    [Fact]
    public async Task AnUnknownDriveIsLookedOn()
    {
        var saved = new RestoreSource("/drive/Kept", _saved[0].Checkpoint);
        var live = new RestoreSource("/drive/Live", null, MarkerId: Guid.NewGuid());
        _restorer.OnDrive = [saved, live];
        using var page = await OpenToPutBack();
        _picked = "/drive";

        page.LookOnCommand.Execute(null);
        await page.Working;

        Assert.Equal(3, page.Folders.Items.Count);
        Assert.Contains("/drive/Kept", page.Folders.Chosen!.Text, StringComparison.Ordinal);
        Assert.Equal(["a.txt"], page.Rows.Select(r => r.Path));
        Assert.Null(page.Problem);
        Assert.Contains("does not know", page.Note, StringComparison.Ordinal);
        Assert.DoesNotContain("no list", page.Note, StringComparison.Ordinal);
        page.Rows[0].IsTicked = true;
        Assert.False(page.PutBackCommand.CanExecute(null));
        page.Selected = page.Rows[0];
        await page.OpenAsync();
        Assert.Equal(["/drive/Kept a.txt"], _copies);

        page.Folders.Chosen = page.Folders.Items[2];
        await page.Working;
        Assert.Contains("no list", page.Note, StringComparison.Ordinal); // so nothing to check the files with
        page.Rows[0].IsTicked = true;
        page.PutElsewhereCommand.Execute(null);
        await page.Restoring!.Working;
        Assert.Equal(live, _restorer.Asked[^1].Source);

        page.LookOnCommand.Execute(null);
        await page.Working;
        Assert.Equal(3, page.Folders.Items.Count); // not twice
        _restorer.OnDrive = [];
        page.LookOnCommand.Execute(null);
        await page.Working;
        Assert.Contains("“/drive”", page.LookNote, StringComparison.Ordinal);
    }

    /// <summary>C5: a new computer has no task yet.</summary>
    [Fact]
    public async Task ADriveCanBeLookedOnWithoutATask()
    {
        _restorer.OnDrive = [new RestoreSource("/drive/Kept", _saved[0].Checkpoint)];
        using var page = TaskCardTests.WithoutContext(() => new RestoreViewModel([], restoring: Restoring(), time: _time));
        Assert.True(page.IsEmpty);

        page.LookOnCommand.Execute(null);
        await page.Working;

        Assert.False(page.IsEmpty);
        Assert.Single(page.Rows);
    }

    /// <summary>TC-2, C6, E6.</summary>
    [Fact]
    public async Task RecentlyRemovedFilesAreListedAndBroughtBack()
    {
        _restorer.Kept = [Kept("Lake/new.jpg", 0, 30), Kept("old.txt", -5, 1)];
        using var page = await OpenToPutBack();
        Assert.False(page.IsRemovedShown);

        page.Sections!.Choose(RestoreSection.Removed);
        await page.Removed!.Working;

        Assert.True(page.IsRemovedShown);
        Assert.Equal([@"Lake\new.jpg", "old.txt"], page.Removed.Rows.Select(r => r.Path));
        Assert.Equal(["30 days", "1 day"], page.Removed.Rows.Select(r => r.DaysLeft));
        Assert.All(page.Removed.Rows, r => Assert.Contains(r.Path, r.Announcement, StringComparison.Ordinal));
        page.Removed.Search = "LAKE";
        Assert.Single(page.Removed.Rows);
        page.Removed.Search = "";
        Assert.False(page.Removed.BringBackCommand.CanExecute(null));
        foreach (var row in page.Removed.Rows)
        {
            row.IsTicked = true;
        }

        Assert.Equal("Put back 2 files", page.Removed.BringBackText);
        page.Removed.BringBackCommand.Execute(null);
        _restorer.Kept = [];
        await page.Restoring!.Working;
        await page.Removed.Working;

        Assert.Equal(["old.txt", "Lake/new.jpg"], _restorer.Brought); // of two versions of a file the newer one stays
        Assert.StartsWith("2 files are back.", page.Restoring.Result, StringComparison.Ordinal);
        Assert.NotNull(page.Removed.NoRows);
        page.Restoring.UndoCommand.Execute(null);
        await page.Restoring.Working;
        Assert.Equal(2, _restorer.Undo.Count);
    }

    /// <summary>It goes on when the page is left, and its result and "Undo" are there when the user is back.</summary>
    [Fact]
    public async Task ARestoreOutlivesThePage()
    {
        var restoring = Restoring();
        using var go = new ManualResetEventSlim();
        _restorer.Answer = (files, target) =>
        {
            go.Wait();
            return Restorer.All(files, target);
        };
        var first = await OpenToPutBack(restoring);
        first.Rows[0].IsTicked = true;
        first.PutBackCommand.Execute(null);
        Assert.True(first.Restoring!.IsWorking);
        first.Dispose();
        using var second = await OpenToPutBack(restoring);
        second.Rows[0].IsTicked = true;
        Assert.False(second.PutBackCommand.CanExecute(null)); // one after the other

        go.Set();
        await second.Restoring!.Working;

        Assert.StartsWith("1 file is back.", second.Restoring.Result, StringComparison.Ordinal);
        Assert.True(second.Restoring.UndoCommand.CanExecute(null));
    }

    [Fact]
    public async Task ItCanBeStopped()
    {
        _restorer.Answer = (_, target) =>
        {
            _restorer.Stop.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
            return new(_restorer.Stop.IsCancellationRequested ? RestoreOutcome.Stopped : RestoreOutcome.Done, target);
        };
        using var page = await OpenToPutBack();
        page.Rows[0].IsTicked = true;
        page.PutBackCommand.Execute(null);

        page.Restoring!.StopCommand.Execute(null);
        await page.Restoring.Working;

        Assert.Contains("stopped", page.Restoring.Problem, StringComparison.Ordinal);
        Assert.False(page.Restoring.UndoCommand.CanExecute(null)); // nothing was done
    }

    private static async Task PutBack(RestoreViewModel page)
    {
        page.TickListedCommand.Execute(null);
        page.PutBackCommand.Execute(null);
        await page.Restoring!.Working;
        await page.Working;
    }

    private RemovedFile Kept(string path, int days, int left) => new(
        Guid.Empty, "/photos", "/photos",
        new SetAsideFile("run", path, _time.GetUtcNow().UtcDateTime.AddDays(days), Guid.Empty, "Photos", SetAsideReason.Replaced, 30, 4096), left);

    private Restoring Restoring() => TaskCardTests.WithoutContext(() => new Restoring(
        _restorer, new RestoreActionViewModel(_restorer), _ => _picked, (source, file, _) =>
        {
            _copies.Add($"{source.Root} {file.Path}");
            return true;
        }));

    private async Task<RestoreViewModel> OpenToPutBack(Restoring? restoring = null)
    {
        var source = Source(_card, () => [.. _saved]) with
        {
            Original = new("/photos", Restorer.Original), From = c => new RestoreSource("", c.Checkpoint, Guid.NewGuid()),
        };
        var page = TaskCardTests.WithoutContext(() => new RestoreViewModel([source], restoring: restoring ?? Restoring(), time: _time));
        await page.Working;
        return page;
    }

    private sealed class Restorer : IFileRestorer
    {
        public static readonly Guid Original = Guid.NewGuid();

        public List<(RestoreSource Source, IReadOnlyList<CheckpointFile> Files, RestoreTarget Target)> Asked { get; } = [];

        public List<RestoreResult> Undo { get; } = [];

        public List<string> Brought { get; } = [];

        public IReadOnlyList<RestoreSource> OnDrive { get; set; } = [];

        public IReadOnlyList<RemovedFile> Kept { get; set; } = [];

        public IReadOnlyList<string> Also { get; set; } = [];

        public CancellationToken Stop { get; private set; }

        public Func<IReadOnlyList<CheckpointFile>, RestoreTarget, RestoreResult> Answer { get; set; } = All;

        public Func<RestoreResult, RestoreResult> Undone { get; set; } = r => r;

        public static RestoreResult All(IReadOnlyList<CheckpointFile> files, RestoreTarget target) =>
            new(RestoreOutcome.Done, target) { Restored = [.. files.Select(f => new RestoredFile(f.Path, f.Path, f.Hash, null))] };

        public RestoreResult PutBack(
            RestoreSource source, IReadOnlyList<CheckpointFile> files, RestoreTarget target, Action<RestoreProgress>? progress,
            CancellationToken cancellationToken)
        {
            Asked.Add((source, files, target));
            Stop = cancellationToken;
            progress?.Invoke(new(0, files.Count, files[0].Path));
            return Answer(files, target);
        }

        RestoreResult IFileRestorer.Undo(RestoreResult done, CancellationToken cancellationToken)
        {
            Undo.Add(done);
            return Undone(done);
        }

        public IReadOnlyList<RemovedFile> Removed() => Kept;

        public RestoreResult BringBack(RemovedFile removed, CancellationToken cancellationToken)
        {
            Brought.Add(removed.File.Path);
            return new(RestoreOutcome.Done, new(removed.Root, removed.PlaceId)) { Restored = [new(removed.File.Path, removed.File.Path, "00", null)] };
        }

        public IReadOnlyList<RestoreSource> LookOn(string folder, CancellationToken cancellationToken) => OnDrive;

        public CheckpointContents ContentsOf(RestoreSource source, CancellationToken cancellationToken) =>
            new([new CheckpointFile("a.txt", 4096, Then, source.Checkpoint is null ? "" : "00")], []);

        public IReadOnlyList<string> AlsoIn(RestoreTarget target) => Also;
    }
}
