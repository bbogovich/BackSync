namespace BackSync.Core.Tests;

/// <summary>Drive letters that lead to made-up computers.</summary>
internal sealed class FakeLetters : IDriveLetters
{
    /// <summary>The letters that lead to another computer, with the address if Windows can name it.</summary>
    public Dictionary<string, string?> Network { get; } = [];

    public bool IsNetwork(string letter) => Network.ContainsKey(letter);

    public string? NetworkAddress(string letter) => Network.GetValueOrDefault(letter);
}
