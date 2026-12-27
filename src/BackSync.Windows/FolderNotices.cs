using BackSync.Core;

namespace BackSync.Windows;

/// <summary>Passes on what Windows tells about the changes in a folder (A-WIN-1.P3).</summary>
public sealed class FolderNotices : IFolderNotices
{
    // The largest that also works for a folder on a network. It is memory that Windows cannot page out.
    private const int BufferBytes = 64 * 1024;

    /// <summary>A watch has ended by itself or lost notices; for the log.</summary>
    public event Action<Exception>? Lost;

    /// <inheritdoc/>
    public IDisposable Watch(string folder, Action<FolderNotice> noticed, Action lost)
    {
        FileSystemWatcher watcher;
        try
        {
            watcher = new FileSystemWatcher(folder);
        }
        catch (ArgumentException e)
        {
            throw new IOException(e.Message, e); // the folder is not there
        }

        try
        {
            watcher.IncludeSubdirectories = true;
            watcher.InternalBufferSize = BufferBytes;
            watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size;
            watcher.Created += (_, e) => Pass(e.Name, true);
            watcher.Deleted += (_, e) => Pass(e.Name, true);
            watcher.Changed += (_, e) => Pass(e.Name, false);
            watcher.Renamed += (_, e) =>
            {
                Pass(e.OldName, true);
                Pass(e.Name, true);
            };
            watcher.Error += (_, e) =>
            {
                Lost?.Invoke(e.GetException());
                lost();
            };
            watcher.EnableRaisingEvents = true;
            return watcher;
        }
        catch
        {
            watcher.Dispose();
            throw;
        }

        // Windows can leave out one of the two names of a renaming. Then nobody knows what has changed.
        void Pass(string? name, bool isNamed)
        {
            if (string.IsNullOrEmpty(name))
            {
                lost();
            }
            else
            {
                noticed(new FolderNotice(name.Replace('\\', '/'), isNamed));
            }
        }
    }
}
