namespace BackSync.Core.Tests;

/// <summary>The external partitions that are connected in a test.</summary>
internal sealed class FakePartitions : IPartitions
{
    public List<Partition> Connected { get; } = [];

    public IReadOnlyList<Partition> GetExternal() => [.. Connected];
}
