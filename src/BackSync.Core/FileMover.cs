namespace BackSync.Core;

/// <summary>The only way to change a place (A-COPY-1).</summary>
public interface IFileMover
{
    /// <summary>Makes the folder <paramref name="path"/> below <paramref name="root"/>; an empty path is the place itself.</summary>
    void CreateFolder(string root, string path);

    /// <summary>Copies one file from a place, which is only read, to the same path in another.</summary>
    void CopyFile(string fromRoot, string toRoot, string path, bool replace, CancellationToken cancellationToken);
}

/// <summary>Changes folders of the file system.</summary>
public sealed class FileMover : IFileMover
{
    private const string PartSuffix = ".backsync-part";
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

    private static string FullPath(string root, string path) =>
        Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));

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
