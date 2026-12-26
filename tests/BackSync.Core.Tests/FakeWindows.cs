using System.Collections.Concurrent;

namespace BackSync.Core.Tests;

/// <summary>Notices that a test gives, or loses by not giving them.</summary>
internal sealed class FakeNotices : IDeviceNotices
{
    public event Action? PartitionsChanged;

    public event Action? NetworkChanged;

    public void GivePartitions() => PartitionsChanged?.Invoke();

    public void GiveNetwork() => NetworkChanged?.Invoke();
}

/// <summary>A network where only some computers answer.</summary>
internal sealed class FakeNetwork : INetworkProbe, IDriveLetters
{
    public HashSet<string> Answering { get; } = [];

    public ConcurrentQueue<string> Probed { get; } = [];

    /// <summary>The letters that lead to another computer, with the address when Windows can name one.</summary>
    public Dictionary<string, string?> Letters { get; } = [];

    public bool Answers(string host)
    {
        Probed.Enqueue(host);
        return Answering.Contains(host);
    }

    public bool IsNetwork(string letter) => Letters.ContainsKey(letter);

    public string? NetworkAddress(string letter) => Letters.GetValueOrDefault(letter);
}

/// <summary>Folders on a network, which can refuse a look or never return from it.</summary>
internal sealed class FakeFolders(MemoryPlaces places) : IPlaceFolders, IDisposable
{
    private readonly ManualResetEventSlim _returns = new(true);

    /// <summary>Why a folder cannot be opened.</summary>
    public Dictionary<string, PlaceState> Refused { get; } = [];

    public ConcurrentQueue<string> Looked { get; } = [];

    /// <summary>The folder that does not answer until <see cref="Return"/>.</summary>
    public string? Hanging { get; private set; }

    public void Hang(string folder)
    {
        _returns.Reset();
        Hanging = folder;
    }

    public void Return()
    {
        Hanging = null;
        _returns.Set();
    }

    public FolderLook Look(string folder)
    {
        Looked.Enqueue(folder);
        if (folder == Hanging)
        {
            _returns.Wait();
        }

        return Refused.TryGetValue(folder, out var state) ? new FolderLook(false) { Refusal = state } : places.Look(folder);
    }

    public DriveMarkerLook LookAtDrive(string root) => places.LookAtDrive(root);

    public void Dispose()
    {
        _returns.Set();
        _returns.Dispose();
    }
}
