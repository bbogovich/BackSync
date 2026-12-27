using System.ComponentModel;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A file in a list of "Get files back", which can be ticked to be put back (SCR-REST-01.A1).</summary>
public abstract class TickedRow : INotifyPropertyChanged
{
    private readonly Action _ticked;
    private readonly string _key;

    /// <param name="ticked">Told when it is ticked or no longer ticked.</param>
    private protected TickedRow(string path, Action ticked)
    {
        _ticked = ticked;
        Path = path.Replace('/', '\\');
        _key = PathNames.Key(Path);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Its name with the folders that it is in, as Windows writes it.</summary>
    public string Path { get; }

    /// <summary>Whether it is to be put back.</summary>
    public bool IsTicked
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Raise(nameof(IsTicked));
                _ticked();
            }
        }
    }

    /// <param name="key">What was typed, as <see cref="PathNames.Key"/> makes it.</param>
    internal bool Matches(string key) => _key.Contains(key, StringComparison.Ordinal);

    /// <param name="property">Null for all of them.</param>
    private protected void Raise(string? property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
