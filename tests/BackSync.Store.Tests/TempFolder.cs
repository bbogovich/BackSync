namespace BackSync.Store.Tests;

/// <summary>A folder of its own for each test, deleted afterwards.</summary>
public abstract class TempFolder : IDisposable
{
    protected string Folder { get; } = Directory.CreateTempSubdirectory("backsync-store-").FullName;

    protected string Database => Path.Combine(Folder, "backsync.db");

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing) => Directory.Delete(Folder, true);
}
