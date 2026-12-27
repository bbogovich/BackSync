using System.ComponentModel;

namespace BackSync.Presentation;

/// <summary>One of several things to choose from.</summary>
public sealed class Choice<T> : INotifyPropertyChanged
{
    private readonly Choices<T> _all;
    private string _text;

    /// <param name="about">What it means, read together with its text.</param>
    internal Choice(Choices<T> all, T value, string text, string? about) => (_all, Value, _text, About) = (all, value, text, about);

    public event PropertyChangedEventHandler? PropertyChanged;

    public T Value { get; }

    public string Text
    {
        get => _text;
        internal set
        {
            if (_text != value)
            {
                _text = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));
            }
        }
    }

    public string? About { get; }

    /// <summary>Choosing it takes the choice from the others; it cannot be unchosen for nothing.</summary>
    public bool IsChosen
    {
        get => _all.Chosen == this;
        set
        {
            if (value)
            {
                _all.Chosen = this;
            }
        }
    }

    internal void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChosen)));
}

/// <summary>Things of which one is chosen, or none yet.</summary>
public sealed class Choices<T> : INotifyPropertyChanged
{
    private readonly Action? _changed;
    private Choice<T>? _chosen;

    /// <param name="changed">Told when another one is chosen.</param>
    public Choices(Action? changed, params IEnumerable<(T Value, string Text, string? About)> items)
    {
        _changed = changed;
        Items = [.. items.Select(i => new Choice<T>(this, i.Value, i.Text, i.About))];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<Choice<T>> Items { get; }

    public Choice<T>? Chosen
    {
        get => _chosen;
        set
        {
            if (value is null || value == _chosen)
            {
                return;
            }

            var before = _chosen;
            _chosen = value;
            before?.Raise();
            value.Raise();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Chosen)));
            _changed?.Invoke();
        }
    }

    /// <summary>Chooses the one with this value.</summary>
    public void Choose(T value) => Chosen = Items.First(i => EqualityComparer<T>.Default.Equals(i.Value, value));
}
