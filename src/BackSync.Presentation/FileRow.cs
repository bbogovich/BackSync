using System.ComponentModel;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A file of a checkpoint in the list of "Get files back" (SCR-REST-01.E4).</summary>
public sealed class FileRow : INotifyPropertyChanged, ITicked
{
    private readonly Func<DateTime, DateTime> _local;
    private readonly bool _isCompared;
    private readonly Action _ticked;
    private readonly string _key;

    /// <param name="isCompared">False when there is nothing on this computer to compare it with.</param>
    /// <param name="ticked">Told when it is ticked or no longer ticked.</param>
    internal FileRow(FileSinceCheckpoint file, Func<DateTime, DateTime> local, bool isCompared, Action ticked)
    {
        (File, _local, _isCompared, _ticked) = (file, local, isCompared, ticked);
        Path = file.Then.Path.Replace('/', '\\');
        _key = PathNames.Key(Path);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Which file it is, what the checkpoint holds and what the folder holds now.</summary>
    public FileSinceCheckpoint File { get; private set; }

    /// <summary>Its name with the folders that it is in, as Windows writes it.</summary>
    public string Path { get; }

    /// <summary>What happened to it; for one that is not known, why.</summary>
    public string What => File.Change switch
    {
        FileChange.Deleted => Texts.RestoreDeleted,
        FileChange.Changed => Texts.RestoreChanged,
        FileChange.Same => Texts.RestoreUnchanged,
        FileChange.ToBeRead => Texts.RestoreToBeRead,
        _ => Texts.Format(Texts.RestoreUnknown, File.Reason switch
        {
            null => _isCompared ? Texts.RestoreNotLooked : Texts.RestoreNotCompared,
            SkipReason.Link => Texts.SkipLink,
            SkipReason.OnlineOnly => Texts.SkipOnlineOnly,
            SkipReason.InUse => Texts.SkipInUse,
            SkipReason.ChangedSince => Texts.SkipChanged,
            _ => Texts.RestoreUnreadable,
        }),
    };

    public string Then => VersionOf(File.Then.ModifiedUtc, File.Then.Size);

    public string Now => File.Now is { } now ? VersionOf(now.ModifiedUtc, now.Size)
        : File.Change == FileChange.Deleted ? Texts.RestoreNothing : Texts.RestoreNotKnown;

    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement => Texts.Format(Texts.RestoreRow, Path, What, Then, Now);

    /// <summary>Whether it is to be put back.</summary>
    public bool IsTicked
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTicked)));
                _ticked();
            }
        }
    }

    /// <summary>Its place in the whole list.</summary>
    internal int Order { get; set; }

    /// <param name="key">What was typed, as <see cref="PathNames.Key"/> makes it.</param>
    internal bool Matches(string key) => _key.Contains(key, StringComparison.Ordinal);

    /// <returns>Whether something else is known now.</returns>
    internal bool Take(FileSinceCheckpoint file)
    {
        if (file == File)
        {
            return false;
        }

        File = file;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        return true;
    }

    private string VersionOf(DateTime modifiedUtc, long size) =>
        Texts.Format(Texts.RestoreVersion, _local(modifiedUtc), SizeText.Of(size));
}
