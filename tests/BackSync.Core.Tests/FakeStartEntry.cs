namespace BackSync.Core.Tests;

/// <summary>What Windows keeps about starting, in memory.</summary>
internal sealed class FakeStartEntry : IStartEntry
{
    public string? Command { get; set; }

    public byte[]? Switch { get; set; }

    public int Writes { get; private set; }

    public Exception? Fails { get; set; }

    public void Write(string command) => Change(command);

    public void Delete() => Change(null);

    private void Change(string? command)
    {
        if (Fails is not null)
        {
            throw Fails;
        }

        Writes++;
        Command = command;
    }
}
