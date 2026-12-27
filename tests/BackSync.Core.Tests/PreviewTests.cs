using System.Reflection;

namespace BackSync.Core.Tests;

/// <summary>R-RUN-003.TC-1 (C1, C3, V1): what the preview says is what a run right after it does.</summary>
public sealed class PreviewTests : IDisposable
{
    private const string A = "laptop:";
    private const string B = "nas:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Noon, 30);

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly Guid _link = Guid.NewGuid();
    private readonly Recorder _recorder;
    private FakeRoom _room = new();
    private bool _isMatched = true;

    public PreviewTests()
    {
        _recorder = new Recorder(_places);
        _ = (_places[A], _places[B]);
        _store.SaveBaseline(_link, [Matches.Root]);
    }

    public void Dispose() => _store.Dispose();

    private SyncEngine Engine(IFileMover mover) => new(_places, mover, _room);

    /// <summary>Looks with a store and a mover that refuse every change.</summary>
    private RunPreview Look(
        bool isBackup, IReadOnlyList<LargeChange>? agreed = null, HeldChanges? held = null, MatchAnswer? answer = null,
        CancellationToken cancellationToken = default)
    {
        var (store, engine) = (OnlyReads.Of<IStore>(_store), Engine(OnlyReads.Of<IFileMover>(_places)));
        engine.Scanned += (_, _) => Assert.Fail("A preview is no run.");
        return isBackup
            ? engine.PreviewBackup(A, B, store, _link, Rule, _isMatched ? null : new(held, () => Assert.Fail("matched")), agreed, null, cancellationToken)
            : engine.PreviewSync(
                A, B, store, _link, Rule, new(_isMatched, "NAS", answer, _ => Assert.Fail("matched")), agreed, null, cancellationToken);
    }

    private RunResult Run(bool isBackup, IReadOnlyList<LargeChange>? agreed = null, HeldChanges? held = null, MatchAnswer? answer = null)
    {
        _recorder.Steps.Clear();
        return isBackup
            ? Engine(_recorder).RunBackup(A, B, _store, _link, Rule, _isMatched ? null : new(held, () => _isMatched = true), agreed, null, default)
            : Engine(_recorder).RunSync(A, B, _store, _link, Rule, new(_isMatched, "NAS", answer, d => _isMatched = d), agreed, null, default);
    }

    private void NewFolders(bool isMatched)
    {
        _isMatched = isMatched;
        foreach (var side in (string[])[A, B])
        {
            _places[side].Clear();
            _places.OnlineOnly[side] = new(StringComparer.OrdinalIgnoreCase);
        }

        _store.RemoveFromBaseline(_link, [.. _store.GetBaseline(_link).Select(e => e.Path)]);
        _store.GetQuestions().ToList().ForEach(q => _store.RemoveQuestion(q.Id));
        _store.SaveBaseline(_link, isMatched ? [Matches.Root] : []);
    }

    private void Change(Random random, int n, int most)
    {
        for (var change = random.Next(1, most); change > 0; change--)
        {
            RandomFolders.Change(_places, random, random.Next(2) == 0 ? A : B, Noon.AddDays(n));
        }

        // The user has brought a file back since the last run (R-RST-002.C7).
        if (random.Next(4) == 0 && _store.GetBaseline(_link).FirstOrDefault(e => !e.IsFolder) is { } known)
        {
            _store.SaveBaseline(_link, [known with { SizeA = BaselineEntry.Changed, BroughtBack = Side.A }]);
        }
    }

    /// <summary>V1: 3,000 random cases of each kind; every tenth begins with a first match.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRunDoesWhatThePreviewSaid(bool isBackup)
    {
        var random = new Random(29);
        Dictionary<string, int> seen = [];
        for (var n = 0; n < 3000; n++)
        {
            if (n % 5 == 0)
            {
                NewFolders(isMatched: n % 10 == 0);
            }

            Change(random, n, _isMatched ? 8 : 40);
            foreach (var question in _store.GetQuestions().Where(_ => random.Next(2) == 0))
            {
                _store.AnswerQuestion(question.Id, (FileAnswer)random.Next(4));
            }

            var before = _places.Describe(A) + _places.Describe(B);
            var isFirst = !_isMatched;
            var preview = Look(isBackup);
            Assert.Equal(before, _places.Describe(A) + _places.Describe(B));
            var result = Run(isBackup);
            Assert.Equal(preview.State == PreviewState.Asks, result.Outcome == RunOutcome.Held);
            if (result.Outcome == RunOutcome.Held)
            {
                Assert.Empty(preview.Steps);
                AssertAsksTheSame(preview, result);
                Count(preview.First is not null ? "asks first" : preview.Match is not null ? "asks to match" : "asks about many");
                var answer = result.Comparison is { } shown ? new MatchAnswer((MatchChoice)random.Next(5), shown) : null;
                preview = Look(isBackup, result.Large, result.Held, answer);
                result = Run(isBackup, result.Large, result.Held, answer);
            }

            Assert.Equal(PreviewState.Known, preview.State);
            Assert.Equal(_recorder.Steps.Where(s => !isFirst || s.Act != PreviewAct.Compare), preview.Steps);
            Assert.Equal(preview.Skipped, result.Skipped);
            var compared = preview.Steps.Where(s => s.Act == PreviewAct.Compare).Select(s => s.Path).ToList();
            Assert.Equal(preview.Questions, result.Questions.Take(preview.Questions.Count));
            Assert.All(result.Questions.Skip(preview.Questions.Count), q => Assert.Contains(q.Path, compared, StringComparer.OrdinalIgnoreCase));
            Assert.Equal(
                (result.Copied, result.Replaced, result.Removed),
                (CountOf(preview, PreviewAct.Copy), CountOf(preview, PreviewAct.Replace), CountOf(preview, PreviewAct.RemoveFile)));
            preview.Steps.ToList().ForEach(s => Count(s.Act.ToString()));
            preview.Skipped.ToList().ForEach(s => Count(s.Reason.ToString()));
            preview.Questions.ToList().ForEach(q => Count(q.Kind.ToString()));
        }

        // It did try them all.
        string[] all = ["CreateFolder", "Copy", "Replace", "RemoveFile", "RemoveFolder", "OnlineOnly", "FileAndFolder", "asks about many"];
        string[] more = isBackup ? ["SetTime", "asks first"] : ["Compare", "TwoVersions", "EditedAndDeleted", "asks to match"];
        Assert.All(all.Concat(more), k => Assert.InRange(seen.GetValueOrDefault(k), 5, int.MaxValue));

        void Count(string kind) => seen[kind] = seen.GetValueOrDefault(kind) + 1;
    }

    private static int CountOf(RunPreview preview, PreviewAct act) => preview.Steps.Count(s => s.Act == act);

    private static void AssertAsksTheSame(RunPreview preview, RunResult result)
    {
        Assert.Equal(result.Held?.Replaced, preview.First?.Replaced);
        Assert.Equal(result.Held?.Removed, preview.First?.Removed);
        Assert.Equal(result.Comparison?.Different, preview.Match?.Different);
        Assert.Equal(result.Comparison?.OnlyOnA, preview.Match?.OnlyOnA);
        Assert.Equal(result.Large.SelectMany(l => l.Files), preview.Large.SelectMany(l => l.Files));
        Assert.Equal(1, (preview.First is null ? 0 : 1) + (preview.Match is null ? 0 : 1) + (preview.Large.Count > 0 ? 1 : 0));
    }

    /// <summary>C3: the run scans and plans again.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFileAddedAfterThePreviewIsCopiedToo(bool isBackup)
    {
        _places[A]["f"] = new("one", Noon);
        Assert.Equal([new PreviewStep(PreviewAct.Copy, "f", Side.B, 3)], Look(isBackup).Steps);
        _places[A]["g"] = new("two", Noon);

        Assert.Equal(2, Run(isBackup).Copied);
    }

    /// <summary>A question that a preview shows is still asked by the run.</summary>
    [Fact]
    public void APreviewIsNoAnswer()
    {
        _isMatched = false;
        _places[A]["f"] = new("newer", Noon);
        _places[B]["f"] = new("old", Noon);

        Assert.Equal("f", Assert.Single(Look(isBackup: true).First!.Replaced).Path);
        Assert.Equal(RunOutcome.Held, Run(isBackup: true).Outcome);
        Assert.Equal("f", Assert.Single(Look(isBackup: false).Match!.Different).Path);
        Assert.Equal(RunOutcome.Held, Run(isBackup: false).Outcome);
    }

    /// <summary>Files that both sides changed to the same size are not read: what comes of them is not known.</summary>
    [Fact]
    public void FilesOfEqualSizeAreNotReadForAPreview()
    {
        _places[A]["f"] = new("mine", Noon);
        _places[B]["f"] = new("your", Noon.AddHours(1));

        Assert.Equal(PreviewAct.Compare, Assert.Single(Look(isBackup: false).Steps).Act);
        Assert.Empty(_places.Read);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRoomThatIsMissingIsTold(bool isBackup)
    {
        _places[A]["f"] = new("12345", Noon);
        _room = new FakeRoom(() => new DriveRoom(3, 0));

        var preview = Look(isBackup);

        Assert.Equal(new PreviewRoom(Side.B, 5, 2), Assert.Single(preview.Room));
        Assert.Equal(2, preview.MissingBytes);
        Assert.Single(preview.Steps);
        Assert.Equal((RunOutcome.Failed, 2L), (Run(isBackup).Outcome, Run(isBackup).MissingBytes));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFolderThatIsAwayOrAStopEndsIt(bool isBackup)
    {
        _places[A]["f"] = new("one", Noon);
        Assert.Equal(PreviewState.Stopped, Look(isBackup, cancellationToken: new CancellationToken(true)).State);
        _places.Remove(B);
        Assert.Equal(PreviewState.Away, Look(isBackup).State);
    }

    /// <summary>Passes on what only reads, and fails the test for everything else.</summary>
    public class OnlyReads : DispatchProxy
    {
        private object _inner = new();

        public static T Of<T>(T inner)
            where T : class
        {
            var proxy = Create<T, OnlyReads>();
            ((OnlyReads)(object)proxy)._inner = inner;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Assert.True(
                targetMethod!.Name.StartsWith("Get", StringComparison.Ordinal) || targetMethod.Name == nameof(IFileMover.Hash), targetMethod.Name);
            return targetMethod.Invoke(_inner, args);
        }
    }

    /// <summary>Notes what a run does as a preview would tell it.</summary>
    private sealed class Recorder(MemoryPlaces places) : IFileMover
    {
        public List<PreviewStep> Steps { get; } = [];

        private void Add(PreviewAct act, string root, string path, long size = 0) => Steps.Add(new(act, path, root == A ? Side.A : Side.B, size));

        private long SizeOf(string root, string path) => places.Find(root, path)!.Size;

        public void CreateFolder(string root, string path)
        {
            Add(PreviewAct.CreateFolder, root, path);
            places.CreateFolder(root, path);
        }

        public CopiedFile CopyFile(
            string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
            string? target = null, Action<long>? copied = null)
        {
            Add(replace is null ? PreviewAct.Copy : PreviewAct.Replace, toRoot, target ?? path, SizeOf(fromRoot, path));
            return places.CopyFile(fromRoot, toRoot, path, replace, cancellationToken, target, copied);
        }

        public void RemoveFile(string root, string path, SetAsideRule rule)
        {
            Add(PreviewAct.RemoveFile, root, path, SizeOf(root, path));
            places.RemoveFile(root, path, rule);
        }

        public void RemoveFolder(string root, string path)
        {
            Add(PreviewAct.RemoveFolder, root, path);
            places.RemoveFolder(root, path);
        }

        public DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc)
        {
            if (!isFolder)
            {
                Add(PreviewAct.SetTime, root, path, SizeOf(root, path));
            }

            return places.SetModified(root, path, isFolder, modifiedUtc);
        }

        public string Hash(string root, string path, CancellationToken cancellationToken)
        {
            if (root == B)
            {
                Add(PreviewAct.Compare, root, path, SizeOf(root, path));
            }

            return places.Hash(root, path, cancellationToken);
        }

        public void DeleteLeftover(string root, string path) => places.DeleteLeftover(root, path);

        public bool CanWrite(string root) => places.CanWrite(root);

        public void WriteMarker(string root, Guid placeId) => places.WriteMarker(root, placeId);

        public void WriteDriveMarker(string root, Guid driveId) => places.WriteDriveMarker(root, driveId);

        public void RemoveMarker(string root, Guid placeId) => places.RemoveMarker(root, placeId);
    }
}
