namespace BackSync.Core.Tests;

/// <summary>The external partitions that are connected in a test.</summary>
internal sealed class FakePartitions : IPartitions
{
    public List<Partition> Connected { get; } = [];

    /// <summary>How often the disks themselves were asked.</summary>
    public int Asked { get; private set; }

    public Exception? Error { get; set; }

    public IReadOnlyList<Partition> GetExternal()
    {
        if (Error is not null)
        {
            throw Error;
        }

        Asked++;
        return [.. Connected];
    }

    public IReadOnlyList<string> GetMounted() => [.. Connected.Select(p => p.Root)];
}
