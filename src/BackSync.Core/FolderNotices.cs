namespace BackSync.Core;

/// <summary>Something was written, made, renamed or deleted in a watched folder. It is only a reason to look (A-SCAN-1.K1).</summary>
/// <param name="Path">The path within the folder, with '/' between the names.</param>
/// <param name="IsNamed">Whether the name came or went, rather than only what it stands for.</param>
public readonly record struct FolderNotice(string Path, bool IsNamed);

/// <summary>What Windows tells about the changes in a folder (A-WIN-1.P3).</summary>
public interface IFolderNotices
{
    /// <summary>
    /// Watches the folder with all that is in it, until the result is disposed. That closes the folder at once, on any
    /// thread, and does not wait for a notice that is being given.
    /// </summary>
    /// <param name="noticed">Called on any thread.</param>
    /// <param name="lost">Called on any thread when notices were lost or the watch has ended by itself.</param>
    /// <exception cref="IOException">The folder cannot be watched.</exception>
    IDisposable Watch(string folder, Action<FolderNotice> noticed, Action lost);
}
