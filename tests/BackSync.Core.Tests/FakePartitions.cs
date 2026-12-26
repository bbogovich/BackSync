namespace BackSync.Core.Tests;

/// <summary>The external partitions that are connected in a test.</summary>
internal sealed class FakePartitions : IPartitions
{
    public List<Partition> Connected { get; } = [];

    /// <summary>How often the disks themselves were asked.</summary>
    public int Asked { get; private set; }

    public Exception? Error { get; set; }

    /// <summary>What Windows calls the device behind a root; another name after it was connected again.</summary>
    public Dictionary<string, string> Devices { get; } = [];

    /// <summary>The roots that were to be left alone the last time.</summary>
    public IReadOnlyCollection<string> LeftAlone { get; private set; } = [];

    public IReadOnlyList<Partition> GetExternal(IReadOnlyCollection<string> except)
    {
        LeftAlone = except;
        if (Error is not null)
        {
            throw Error;
        }

        Asked++;
        return [.. Connected.Where(p => !except.Contains(p.Root))];
    }

    public IReadOnlyList<string> GetMounted() => [.. Connected.Select(p => $"{p.Root} {Devices.GetValueOrDefault(p.Root)}")];
}
