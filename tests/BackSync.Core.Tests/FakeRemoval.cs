namespace BackSync.Core.Tests;

/// <summary>Stands for the part of Windows that lets go of drives, and writes down what it was asked.</summary>
internal sealed class FakeRemoval(List<string> calls) : IDriveRemoval
{
    public event Action<string>? Announced;

    public event Action<string>? Cancelled;

    public bool Allows { get; set; } = true;

    /// <summary>Whether BackSync can be told about removals.</summary>
    public bool CanWatch { get; set; } = true;

    public string[] SameDrive { get; set; } = [];

    public Action? DuringEject { get; set; }

    public IReadOnlyList<string> PartitionsWith(string root) => SameDrive;

    public bool Eject(string root)
    {
        calls.Add("eject " + root);
        DuringEject?.Invoke();
        return Allows;
    }

    public IDisposable? Watch(string root)
    {
        if (!CanWatch)
        {
            return null;
        }

        calls.Add("watch " + root);
        return new Handle(() => calls.Add("close " + root));
    }

    public void Announce(string root) => Announced?.Invoke(root);

    public void Cancel(string root) => Cancelled?.Invoke(root);

    private sealed class Handle(Action close) : IDisposable
    {
        public void Dispose() => close();
    }
}
