using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Carries out the answers to a question about a large change of one backup (R-SAF-002.C6, C7).</summary>
/// <param name="PutBack">Runs on a thread of its own.</param>
public sealed record LargeChangeAnswers(
    Action<Guid, LargeChange> Agree, Func<Guid, LargeChange, CancellationToken, RunResult> PutBack);

/// <summary>What is asked about an unusually large change (DLG-SAFE-02). Closing it changes nothing.</summary>
public sealed class LargeChangeViewModel : INotifyPropertyChanged
{
    private const int FirstFolders = 5;

    private readonly Func<Task> _proceed;
    private readonly Func<Task> _putBack;
    private readonly IReadOnlyList<FolderCount> _all;

    /// <param name="arose">The folder where the files are gone or changed.</param>
    /// <param name="other">The folder that would be made the same.</param>
    public LargeChangeViewModel(
        CardSetup setup, string arose, string other, LargeChange change, Func<Task> proceed, Func<Task> putBack)
    {
        (_proceed, _putBack) = (proceed, putBack);
        Change = change;
        What = WhatOf(change, arose);
        var where = setup.Changed(other);
        var isKept = setup.KeepDays > 0;
        var (gone, changed) = (change.Gone, change.Changed);
        var files = FilesOf(gone + changed);
        Title = Texts.Format(changed == 0 ? Texts.LargeTitleGone : gone == 0 ? Texts.LargeTitleChanged : Texts.LargeTitleBoth, files);
        ProceedText = changed == 0 ? Texts.Format(Texts.LargeProceedGone, files, where)
            : gone == 0 ? Texts.Format(Texts.LargeProceedChanged, files, where)
            : Texts.Format(Texts.LargeProceedBoth, gone, changed, where);
        FilesHeader = changed == 0 ? Texts.LargeFilesGone : gone == 0 ? Texts.LargeFilesChanged : Texts.LargeFilesBoth;
        string?[] parts =
        [
            StillThere(setup, other),
            changed > 0 ? Texts.LargeWarning : null,
            change.Earlier > 0 ? Texts.Format(isKept ? Texts.LargeEarlier : Texts.LargeEarlierNotKept, FilesOf(change.Earlier)) : null,
            isKept ? Texts.Format(Texts.LargeKept, setup.KeepDays, where) : Texts.LargeNotKept,
        ];
        Explanation = string.Join("\n\n", parts.Where(p => p is not null));
        _all = [.. change.ByFolder().Select(f => f.Folder.Length == 0 ? f with { Folder = Texts.LargeNoFolder } : f)];
        Folders = [.. _all.Take(FirstFolders)];
        ShowAllCommand = new RelayCommand(ShowAll, () => ShowAllText is not null);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    /// <summary>The numbers and the side where the files are gone or changed (E1).</summary>
    public string What { get; }

    public string Explanation { get; }

    public string FilesHeader { get; }

    /// <summary>The folders concerned, those with the most files first (E2).</summary>
    public IReadOnlyList<FolderCount> Folders { get; private set; }

    /// <summary>Null when all folders are shown.</summary>
    public string? ShowAllText => Folders.Count < _all.Count ? Texts.Format(Texts.LargeShowAll, _all.Count) : null;

    public ICommand ShowAllCommand { get; }

    /// <summary>What going ahead does, with its number of files (E3).</summary>
    public string ProceedText { get; }

    public LargeChange Change { get; }

    /// <summary>Goes ahead with what is shown here, and runs the backup.</summary>
    public Task ProceedAsync() => _proceed();

    /// <summary>Brings the files back to where they are gone or changed, and runs the backup.</summary>
    public Task PutBackAsync() => _putBack();

    internal static string FilesOf(int count) => count == 1 ? Texts.HeldFilesOne : Texts.Format(Texts.HeldFilesMany, count);

    internal static string StillThere(CardSetup setup, string other) =>
        Texts.Format(setup.Pick(Texts.LargeStillThere, Texts.LargeStillThereSame), other);

    /// <summary>What has happened to the folder, in one sentence.</summary>
    internal static string WhatOf(LargeChange change, string original) => change switch
    {
        { IsEmpty: true } => Texts.Format(Texts.LargeEmpty, original),
        { Changed: 0 } => Texts.Format(change.Gone == 1 ? Texts.LargeGoneOne : Texts.LargeGoneMany, original, change.Gone, change.Known),
        { Gone: 0 } => Texts.Format(change.Changed == 1 ? Texts.LargeChangedOne : Texts.LargeChangedMany, original, change.Changed, change.Known),
        _ => Texts.Format(Texts.LargeGoneAndChanged, original, change.Gone, change.Known, change.Changed),
    };

    private void ShowAll()
    {
        Folders = _all;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
    }
}
