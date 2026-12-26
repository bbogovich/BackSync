using System.Text;

namespace BackSync.Core;

/// <summary>The only way to change a place (A-COPY-1).</summary>
public interface IFileMover
{
    /// <summary>Makes the folder <paramref name="path"/> below <paramref name="root"/>; an empty path is the place itself, for BackSync's own folders.</summary>
    void CreateFolder(string root, string path);

    /// <summary>Copies one file from a place, which is only read, to the same path in another.</summary>
    void CopyFile(string fromRoot, string toRoot, string path, bool replace, CancellationToken cancellationToken);

    /// <summary>Tries out whether files can be made in the place, and leaves nothing behind.</summary>
    bool CanWrite(string root);

    /// <summary>Writes the marker of the place in its hidden folder, or replaces it as a whole.</summary>
    void WriteMarker(string root, Guid placeId);
}

/// <summary>Changes folders of the file system.</summary>
public sealed class FileMover : IFileMover
{
    internal const string PartSuffix = ".backsync-part";
    private const int ChunkSize = 1024 * 1024;

    /// <inheritdoc/>
    public void CreateFolder(string root, string path) => Directory.CreateDirectory(FullPath(root, path));

    /// <inheritdoc/>
    public void CopyFile(string fromRoot, string toRoot, string path, bool replace, CancellationToken cancellationToken)
    {
        var target = FullPath(toRoot, path);
        var part = target + PartSuffix;
        cancellationToken.ThrowIfCancellationRequested();

        // Fails when another program has the file open for writing, so half-saved contents are never copied.
        using var source = new FileStream(
            FullPath(fromRoot, path), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1, FileOptions.SequentialScan);
        try
        {
            using (var copy = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 1))
            {
                var buffer = new byte[(int)Math.Clamp(source.Length, 1, ChunkSize)];
                int read;
                while ((read = source.Read(buffer)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    copy.Write(buffer, 0, read);
                }
            }

            // Read from the open file: it belongs to the contents just copied, whatever the scan saw.
            File.SetLastWriteTimeUtc(part, File.GetLastWriteTimeUtc(source.SafeFileHandle));
            File.Move(part, target, replace);
        }
        catch
        {
            DeleteQuietly(part);
            throw;
        }
    }

    /// <inheritdoc/>
    public bool CanWrite(string root)
    {
        try
        {
            using var probe = new FileStream(
                Path.Combine(root, PlaceMarker.FolderName + "-check" + PartSuffix),
                FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <inheritdoc/>
    public void WriteMarker(string root, Guid placeId)
    {
        var folder = PlaceMarker.FolderIn(root);
        var isNew = !Directory.Exists(folder);
        var target = PlaceMarker.PathIn(root);
        var part = target + PartSuffix;
        try
        {
            Directory.CreateDirectory(folder);
            HideQuietly(folder);
            using (var file = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(Encoding.UTF8.GetBytes(PlaceMarker.Write(placeId)));
                file.Flush(flushToDisk: true);
            }

            File.Move(part, target, overwrite: true);
        }
        catch
        {
            DeleteQuietly(part);
            if (isNew)
            {
                DeleteFolderQuietly(folder);
            }

            throw;
        }
    }

    private static string FullPath(string root, string path) =>
        Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));

    private static void HideQuietly(string folder)
    {
        try
        {
            File.SetAttributes(folder, File.GetAttributes(folder) | FileAttributes.Hidden);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Some network drives keep no attributes. The marker does its work in a visible folder too.
        }
    }

    private static void DeleteFolderQuietly(string folder)
    {
        try
        {
            Directory.Delete(folder); // only when it is empty
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The first error is the one to report; an empty folder of BackSync harms nothing.
        }
    }

    private static void DeleteQuietly(string part)
    {
        try
        {
            File.Delete(part);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The first error is the one to report; the part never carries a real file's name.
        }
    }
}
