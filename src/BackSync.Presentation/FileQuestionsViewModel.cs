using System.ComponentModel;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Where the questions about files come from, and where their answers go (R-SAF-001).</summary>
/// <param name="Paths">The files that wait, from what is remembered. The others can take long and run on a thread of their own.</param>
/// <param name="Answer">False when nothing was decided, because a version has changed since it was shown.</param>
/// <param name="Open">Opens a copy of one version. False when that did not work.</param>
public sealed record FileQuestionSource(
    Func<IReadOnlyList<string>> Paths, Func<IReadOnlyList<WaitingFile>> Look, Func<Guid, FileAnswer, bool> Answer, Func<Guid, Side, bool> Open);

/// <summary>One of the two versions, or that there is none (DLG-SAFE-01.E2, E3). Neither is recommended (R-SAF-001.C8).</summary>
/// <param name="KeepName">What the button is called for a screen reader, with the place.</param>
/// <param name="JustChanged">Said when it is another version than the one shown before; otherwise null.</param>
public sealed record FileVersion(
    Side Side, string Place, string Details, string KeepText, string KeepName, string OpenName, bool CanOpen, string? JustChanged);

/// <summary>Asks about the files that are not the same in both places, one by one (DLG-SAFE-01).</summary>
/// <remarks>Closing it decides nothing. Use it on the thread of the user interface.</remarks>
public sealed class FileQuestionsViewModel : INotifyPropertyChanged
{
    private readonly FileQuestionSource _source;
    private readonly TimeProvider _time;
    private readonly Action<OpenQuestion> _settled;
    private readonly RelayCommand _previous;
    private readonly RelayCommand _next;

    // The sides that have changed while the user looked at them, for each question by its link and path.
    private readonly HashSet<(Guid, string, Side)> _changed = [];
    private IReadOnlyList<WaitingFile> _waiting;
    private int _at;
    private int _answers;

    /// <param name="waiting">At least one.</param>
    /// <param name="first">The one to begin with, if it is still open.</param>
    /// <param name="settled">Told of each question that was answered.</param>
    public FileQuestionsViewModel(
        FileQuestionSource source, IReadOnlyList<WaitingFile> waiting, SyncQuestion? first = null, TimeProvider? time = null,
        Action<OpenQuestion>? settled = null)
    {
        (_source, _waiting, _time, _settled) = (source, waiting, time ?? TimeProvider.System, settled ?? (_ => { }));
        var paths = waiting.Select(w => w.Question.Asked.Path).ToList();
        _at = first is null ? 0 : Math.Max(0, paths.IndexOf(first.Path));
        _previous = new RelayCommand(() => Go(-1), () => _at > 0);
        _next = new RelayCommand(() => Go(1), () => _at < _waiting.Count - 1);
        (First, Second) = (VersionOf(Side.A), VersionOf(Side.B));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>No question is left.</summary>
    public event EventHandler? Finished;

    public string Title => Texts.Format(IsDeleted ? Texts.NotifyChangedAndDeletedTitle : Texts.NotifyTwoVersionsTitle, NameOf(Asked.Path));

    /// <summary>The folder that the file is in.</summary>
    public string Folder => Asked.Path.LastIndexOf('/') is > 0 and var end ? Asked.Path[..end] : Texts.FileInTop;

    /// <summary>Like "1 of 3", or null when there is only one.</summary>
    public string? Position => _waiting.Count > 1 ? Texts.Format(Texts.FilePosition, _at + 1, _waiting.Count) : null;

    public System.Windows.Input.ICommand PreviousCommand => _previous;

    public System.Windows.Input.ICommand NextCommand => _next;

    public string Explanation => IsDeleted
        ? Texts.Format(Texts.FileWhatDeleted, Asked.A is null ? Current.PlaceB : Current.PlaceA, Asked.A is null ? Current.PlaceA : Current.PlaceB)
        : Asked.HasFolder ? Texts.FileWhatFolder : Texts.Format(Texts.FileWhatTwo, Current.PlaceA, Current.PlaceB);

    public FileVersion First { get; private set; }

    public FileVersion Second { get; private set; }

    public bool CanKeepBoth => Asked.CanBeAnswered(FileAnswer.Both);

    /// <summary>That the answer has to wait for a place, or null (S3).</summary>
    public string? AwayText => Current.AwayA ? Texts.Format(Texts.FileAway, Current.PlaceA)
        : Current.AwayB ? Texts.Format(Texts.FileAway, Current.PlaceB) : null;

    /// <summary>What <see cref="ForAll"/> says, or null when no other question can have the same answer (E7).</summary>
    public string? ForAllText => Alike().Count switch
    {
        0 => null,
        1 => Texts.FileForAllOne,
        var others => Texts.Format(Texts.FileForAllMany, others),
    };

    /// <summary>For how long the version that is not kept can be brought back: 30 days at least (R-SAF-001.C4).</summary>
    public string KeptText => Texts.Format(Texts.FileKept, SetAsideRule.AtLeastThirty(Current.KeepDays));

    /// <summary>Whether the next answer is for the others too.</summary>
    public bool ForAll { get; set; }

    /// <summary>Why a version was not opened, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>False while an answer is being remembered.</summary>
    public bool IsReady { get; private set; } = true;

    private WaitingFile Current => _waiting[_at];

    private SyncQuestion Asked => Current.Question.Asked;

    private bool IsDeleted => Asked.Kind == QuestionKind.EditedAndDeleted;

    /// <summary>Keeps this version. For a side where the file was deleted, that deletes it on the other side as well.</summary>
    public Task ChooseAsync(FileVersion version)
    {
        var isDeletion = (version.Side == Side.A ? Asked.A : Asked.B) is null;
        return AnswerAsync(asked =>
            !IsDeleted ? version.Side == Side.A ? FileAnswer.First : FileAnswer.Second
            : isDeletion ? FileAnswer.Delete
            : asked.A is null ? FileAnswer.Second : FileAnswer.First);
    }

    public Task KeepBothAsync() => AnswerAsync(_ => FileAnswer.Both);

    /// <summary>Opens a copy, so that nothing is changed by looking at it.</summary>
    public async Task OpenAsync(FileVersion version)
    {
        var id = Current.Question.Id;
        var isOpen = await Task.Run(() => _source.Open(id, version.Side));
        Problem = isOpen ? null : Texts.FileNotOpened.With(version.Place);
        Show();
    }

    /// <summary>Looks whether the versions are still the ones that are shown (S2).</summary>
    public async Task RefreshAsync()
    {
        if (!IsReady)
        {
            return;
        }

        var answers = _answers;
        IReadOnlyList<WaitingFile> waiting;
        try
        {
            waiting = await Task.Run(_source.Look);
        }
        catch (Exception)
        {
            return; // what is shown stays, and an answer is checked again anyway
        }

        // What was found before an answer is old.
        if (IsReady && answers == _answers)
        {
            Take(waiting);
        }
    }

    private async Task AnswerAsync(Func<SyncQuestion, FileAnswer> answerTo)
    {
        if (!IsReady)
        {
            return;
        }

        List<(OpenQuestion Question, FileAnswer Answer)> answers =
            [.. (ForAll ? Alike().Prepend(Current) : [Current]).Select(w => (w.Question, answerTo(w.Question.Asked)))];
        _answers++;
        (IsReady, ForAll, Problem) = (false, false, null);
        Show();
        try
        {
            var (settled, waiting) = await Task.Run(() =>
                (answers.Where(a => _source.Answer(a.Question.Id, a.Answer)).Select(a => a.Question).ToList(), _source.Look()));
            settled.ForEach(_settled);
            Take(waiting);
        }
        finally
        {
            IsReady = true;
            Show();
        }
    }

    /// <summary>The other questions of the same kind between the same two places: only there the answer means the same.</summary>
    private List<WaitingFile> Alike() =>
        [.. _waiting.Where(w => w != Current && w.Question.LinkId == Current.Question.LinkId
            && w.Question.Asked.Kind == Asked.Kind && w.Question.Asked.HasFolder == Asked.HasFolder)];

    private void Take(IReadOnlyList<WaitingFile> waiting)
    {
        if (waiting.Count == 0)
        {
            Finished?.Invoke(this, EventArgs.Empty);
            return;
        }

        foreach (var (now, before) in waiting.Join(_waiting, KeyOf, KeyOf, (now, before) => (now.Question, before.Question)))
        {
            foreach (var side in (Side[])[Side.A, Side.B])
            {
                if (now.Id != before.Id && EntryOf(now, side) != EntryOf(before, side))
                {
                    _changed.Add((now.LinkId, now.Asked.Path, side));
                }
            }
        }

        // The one that is shown stays, or the one after it comes.
        var shown = waiting.ToList().FindIndex(w => KeyOf(w) == KeyOf(Current));
        _at = shown >= 0 ? shown : Math.Min(_at, waiting.Count - 1);
        _waiting = waiting;
        Show();

        static (Guid, string) KeyOf(WaitingFile file) => (file.Question.LinkId, file.Question.Asked.Path);

        static FileEntry? EntryOf(OpenQuestion question, Side side) => side == Side.A ? question.Asked.A : question.Asked.B;
    }

    private void Go(int steps)
    {
        (_at, Problem) = (_at + steps, null);
        Show();
    }

    private void Show()
    {
        // The same object as long as it says the same, so that its buttons keep the focus.
        var (first, second) = (VersionOf(Side.A), VersionOf(Side.B));
        (First, Second) = (first == First ? First : first, second == Second ? Second : second);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _previous.RaiseCanExecuteChanged();
        _next.RaiseCanExecuteChanged();
    }

    private FileVersion VersionOf(Side side)
    {
        var (entry, place, isAway) = side == Side.A ? (Asked.A, Current.PlaceA, Current.AwayA) : (Asked.B, Current.PlaceB, Current.AwayB);
        var details = entry is null ? Texts.FileDeleted : Texts.Format(
            entry.IsFolder ? Texts.FileFolderDetails : Texts.FileDetails,
            TimeZoneInfo.ConvertTimeFromUtc(entry.ModifiedUtc, _time.LocalTimeZone), SizeText.Of(entry.Size));
        var keep = entry is null ? Texts.FileDelete
            : !IsDeleted ? Texts.FileKeepThis
            : entry.IsFolder ? Texts.FileKeepFolder : Texts.FileKeep;
        return new FileVersion(
            side, place, details, keep, Texts.Format(Texts.FileKeepName, place, keep), Texts.Format(Texts.FileOpenName, place),
            entry is { IsFolder: false } && !isAway,
            _changed.Contains((Current.Question.LinkId, Asked.Path, side)) ? Texts.FileJustChanged : null);
    }

    internal static string NameOf(string path) => path[(path.LastIndexOf('/') + 1)..];
}
