namespace BackSync.Core.Tests;

/// <summary>Watched folders whose notices a test gives, or loses by not giving them.</summary>
internal sealed class FakeFolderNotices : IFolderNotices
{
    private readonly Dictionary<string, (Action<FolderNotice> Noticed, Action Lost)> _watched = [];

    /// <summary>The folders that are watched now.</summary>
    public IReadOnlyList<string> Watched => [.. _watched.Keys.Order(StringComparer.Ordinal)];

    /// <summary>The folders that cannot be watched.</summary>
    public HashSet<string> Refused { get; } = [];

    /// <summary>Called when a watch starts.</summary>
    public Action<string>? Starting { get; set; }

    public IDisposable Watch(string folder, Action<FolderNotice> noticed, Action lost)
    {
        Starting?.Invoke(folder);
        if (Refused.Contains(folder))
        {
            throw new IOException();
        }

        _watched.Add(folder, (noticed, lost)); // a folder is never watched twice
        return new Handle(() => _watched.Remove(folder));
    }

    public void Change(string folder, string path) => Give(folder, new FolderNotice(path, false));

    public void Give(string folder, FolderNotice notice)
    {
        if (_watched.TryGetValue(folder, out var watch))
        {
            watch.Noticed(notice);
        }
    }

    public void Lose(string folder) => _watched[folder].Lost();

    private sealed class Handle(Action close) : IDisposable
    {
        public void Dispose() => close();
    }
}
