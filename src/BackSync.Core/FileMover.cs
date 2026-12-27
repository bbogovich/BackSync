using System.Security.Cryptography;
using System.Text;

namespace BackSync.Core;

/// <summary>The only way to change a place, or to read the files in it (A-COPY-1).</summary>
public interface IFileMover
{
    /// <summary>Makes the folder <paramref name="path"/> below <paramref name="root"/>; an empty path is the place itself, for BackSync's own folders.</summary>
    void CreateFolder(string root, string path);

    /// <summary>Copies one file from a place, which is only read, to another.</summary>
    /// <param name="replace">How the file that is there is set aside; null when there must be none.</param>
    /// <param name="target">The path in the other place, when it is spelled differently there; null for the same one.</param>
    /// <param name="copied">Told now and then how much of the file has been copied.</param>
    /// <exception cref="FileInUseException">Another program has one of the two files open.</exception>
    CopiedFile CopyFile(string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
        string? target = null, Action<long>? copied = null);

    /// <summary>Takes a file out of the place: it is set aside, or deleted when the rule keeps nothing.</summary>
    void RemoveFile(string root, string path, SetAsideRule rule);

    /// <summary>Removes a folder that is empty; it fails when the folder holds anything.</summary>
    void RemoveFolder(string root, string path);

    /// <summary>Gives a file or folder the time at which it was changed, and returns the time as the place reports it.</summary>
    DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc);

    /// <summary>Reads a file and returns the SHA-256 of its contents, in hexadecimal digits.</summary>
    /// <exception cref="FileInUseException">Another program has the file open for writing.</exception>
    string Hash(string root, string path, CancellationToken cancellationToken);

    /// <summary>Deletes what is left of a copy that was cut off, if that is possible.</summary>
    void DeleteLeftover(string root, string path);

    /// <summary>Tries out whether files can be made in the place, and leaves nothing behind.</summary>
    bool CanWrite(string root);

    /// <summary>Writes the marker of the place in its hidden folder, or replaces it as a whole.</summary>
    void WriteMarker(string root, Guid placeId);

    /// <summary>Writes the marker of a drive in a hidden folder at its root, or replaces it as a whole.</summary>
    void WriteDriveMarker(string root, Guid driveId);

    /// <summary>Removes the marker of the place if it is this one's, and its folder when nothing else is in it. It never fails.</summary>
    void RemoveMarker(string root, Guid placeId);
}

/// <summary>A copy that was made.</summary>
/// <param name="CopyModifiedUtc">The time as the destination reports it, which may be less exact than the original's.</param>
/// <param name="Hash">The SHA-256 of the contents, in hexadecimal digits.</param>
public sealed record CopiedFile(long Size, DateTime OriginalModifiedUtc, DateTime CopyModifiedUtc, string Hash)
{
    /// <summary>Where the file that was replaced is now, in full; null when there was none or it was not kept.</summary>
    internal string? Aside { get; init; }
}

/// <summary>What was copied is not what it was to be, so it was given up (R-RST-002.C3).</summary>
internal sealed class DamagedFileException() : IOException("The contents are not those that were expected.");

/// <summary>A file cannot be used now because another program has it open.</summary>
public sealed class FileInUseException(IOException inner) : IOException(inner.Message, inner);

/// <summary>Changes folders of the file system.</summary>
public sealed class FileMover : IFileMover
{
    internal const string PartSuffix = ".backsync-part";
    private const int ChunkSize = 1024 * 1024;

    private readonly DestinationFiles _files;

    public FileMover()
        : this(new DestinationFiles())
    {
    }

    internal FileMover(DestinationFiles files)
    {
        _files = files;
        SetAside = new SetAsideStore(files);
    }

    /// <summary>The files that were replaced or removed.</summary>
    public SetAsideStore SetAside { get; }

    /// <inheritdoc/>
    public void CreateFolder(string root, string path) => Directory.CreateDirectory(Paths.Full(root, path));

    /// <inheritdoc/>
    public CopiedFile CopyFile(
        string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
        string? target = null, Action<long>? copied = null) =>
        Copy(fromRoot, toRoot, path, replace, target ?? path, copied, null, cancellationToken);

    /// <summary>Copies a file only if its contents have this fingerprint. The place is unchanged until that is known.</summary>
    /// <param name="placing">Called when the copy is complete and right, just before it gets its name.</param>
    /// <exception cref="DamagedFileException">They have another.</exception>
    internal CopiedFile CopyChecked(
        string fromRoot, string toRoot, string path, string target, SetAsideRule? replace, string expected, Action placing,
        CancellationToken cancellationToken) =>
        Copy(fromRoot, toRoot, path, replace, target, null, hash =>
        {
            if (!string.Equals(hash, expected, StringComparison.OrdinalIgnoreCase))
            {
                throw new DamagedFileException();
            }

            if (replace is not null)
            {
                CheckNotInUse(toRoot, target);
            }

            placing();
        }, cancellationToken);

    /// <summary>Whether a file that is there can be set aside now, as far as that can be told without trying.</summary>
    /// <exception cref="FileInUseException">Another program has it open.</exception>
    internal static void CheckNotInUse(string root, string path)
    {
        try
        {
            if (File.Exists(Paths.Full(root, path)))
            {
                OpenToRead(root, path).Dispose();
            }
        }
        catch (IOException e) when (IsInUse(e))
        {
            throw new FileInUseException(e);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // It cannot be read, which does not keep it from being set aside; if that fails too, it is said then.
        }
    }

    private CopiedFile Copy(
        string fromRoot, string toRoot, string path, SetAsideRule? replace, string target, Action<long>? copied,
        Action<string>? check, CancellationToken cancellationToken)
    {
        var part = Paths.Full(toRoot, target) + PartSuffix;
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var source = OpenToRead(fromRoot, path);
            try
            {
                var (size, modified, hash) = WritePart(source, part, copied, cancellationToken);
                _files.SetModified(part, modified);
                var reported = File.GetLastWriteTimeUtc(part);
                check?.Invoke(hash);
                var aside = GiveName(part, toRoot, target, replace);
                return new CopiedFile(size, modified, reported, hash) { Aside = aside };
            }
            catch
            {
                Quietly(() => _files.Delete(part));
                throw;
            }
        }
        catch (IOException e) when (IsInUse(e))
        {
            throw new FileInUseException(e);
        }
    }

    /// <inheritdoc/>
    public void RemoveFile(string root, string path, SetAsideRule rule)
    {
        try
        {
            if (rule.KeepDays > 0)
            {
                SetAside.Keep(root, path, rule, SetAsideReason.Removed);
            }
            else
            {
                _files.Delete(Paths.Full(root, path));
            }
        }
        catch (IOException e) when (IsInUse(e))
        {
            throw new FileInUseException(e);
        }
    }

    /// <inheritdoc/>
    public void RemoveFolder(string root, string path) => _files.DeleteFolder(Paths.Full(root, path));

    /// <inheritdoc/>
    public DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc)
    {
        var full = Paths.Full(root, path);
        try
        {
            if (isFolder)
            {
                _files.SetFolderModified(full, modifiedUtc);
            }
            else
            {
                _files.SetModified(full, modifiedUtc);
            }

            return File.GetLastWriteTimeUtc(full);
        }
        catch (IOException e) when (IsInUse(e))
        {
            throw new FileInUseException(e);
        }
    }

    /// <inheritdoc/>
    public string Hash(string root, string path, CancellationToken cancellationToken) => Hash(root, path, null, cancellationToken);

    /// <param name="read">Called with the bytes of each part that was read.</param>
    internal static string Hash(string root, string path, Action<long>? read, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var source = OpenToRead(root, path);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[(int)Math.Clamp(source.Length, 1, ChunkSize)];
            int count;
            while ((count = source.Read(buffer)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                hash.AppendData(buffer, 0, count);
                read?.Invoke(count);
            }

            return Convert.ToHexString(hash.GetHashAndReset());
        }
        catch (IOException e) when (IsInUse(e))
        {
            throw new FileInUseException(e);
        }
    }

    /// <inheritdoc/>
    public void DeleteLeftover(string root, string path)
    {
        if (path.EndsWith(PartSuffix, StringComparison.OrdinalIgnoreCase))
        {
            Quietly(() => _files.Delete(Paths.Full(root, path)));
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
    public void WriteMarker(string root, Guid placeId) => Write(Marker.Place, root, placeId);

    /// <inheritdoc/>
    public void WriteDriveMarker(string root, Guid driveId) => Write(Marker.Drive, root, driveId);

    /// <inheritdoc/>
    public void RemoveMarker(string root, Guid placeId) => Quietly(() =>
    {
        if (Marker.Place.ReadIn(root) == placeId)
        {
            File.Delete(Marker.Place.PathIn(root));
            Directory.Delete(Marker.Place.FolderIn(root)); // only when it is empty
        }
    });

    private static void Write(Marker marker, string root, Guid id)
    {
        var folder = marker.FolderIn(root);
        var isNew = !Directory.Exists(folder);
        var target = marker.PathIn(root);
        var part = target + PartSuffix;
        try
        {
            Paths.CreateHidden(folder);
            using (var file = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(Encoding.UTF8.GetBytes(marker.Write(id)));
                file.Flush(flushToDisk: true);
            }

            File.Move(part, target, overwrite: true);
        }
        catch
        {
            Quietly(() => File.Delete(part));
            if (isNew)
            {
                Quietly(() => Directory.Delete(folder)); // only when it is empty
            }

            throw;
        }
    }

    /// <summary>Fails when another program has the file open for writing, so half-saved contents are never read.</summary>
    private static FileStream OpenToRead(string root, string path) => new(
        Paths.Full(root, path), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1,
        FileOptions.SequentialScan);

    /// <summary>
    /// Writes the contents under the temporary name and through to the drive. The source is closed as soon as it is
    /// read, so that a slow drive keeps nobody from saving it (R-CPY-001.C5).
    /// </summary>
    private (long Size, DateTime ModifiedUtc, string Hash) WritePart(
        FileStream source, string part, Action<long>? copied, CancellationToken cancellationToken)
    {
        using var read = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var written = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long size = 0;
        DateTime modified;
        using (var copy = _files.Create(part))
        {
            var buffer = new byte[(int)Math.Clamp(source.Length, 1, ChunkSize)];
            int count;
            while ((count = source.Read(buffer)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                read.AppendData(buffer, 0, count);
                copy.Write(buffer, 0, count);
                written.AppendData(buffer, 0, count);
                size += count;
                copied?.Invoke(size);
            }

            // Read from the open file: it belongs to the contents just copied, whatever the scan saw.
            modified = File.GetLastWriteTimeUtc(source.SafeFileHandle);
            source.Dispose();
            copy.Flush(flushToDisk: true);
        }

        var hash = read.GetHashAndReset();
        if (new FileInfo(part).Length != size || !hash.AsSpan().SequenceEqual(written.GetHashAndReset()))
        {
            throw new IOException("The copy differs from the original.");
        }

        return (size, modified, Convert.ToHexString(hash));
    }

    /// <summary>
    /// Gives a complete copy its real name. The earlier file is set aside first, and put back if the new one does not
    /// get the name. A power cut between the two leaves it set aside, and the next run copies the file again.
    /// </summary>
    private string? GiveName(string part, string root, string path, SetAsideRule? replace)
    {
        var target = Paths.Full(root, path);
        var kept = replace is { KeepDays: > 0 } && File.Exists(target)
            ? SetAside.Keep(root, path, replace, replace.WhenReplaced)
            : null;
        try
        {
            _files.Move(part, target, replace is { KeepDays: 0 });
            return kept;
        }
        catch when (kept is not null)
        {
            SetAside.PutBack(root, path, kept);
            throw;
        }
    }

    /// <summary>ERROR_SHARING_VIOLATION and ERROR_LOCK_VIOLATION; elsewhere, where only tests run, EAGAIN.</summary>
    private static bool IsInUse(IOException e) =>
        OperatingSystem.IsWindows() ? (e.HResult & 0xFFFF) is 32 or 33 : e.HResult is 11 or 35;

    private static void Quietly(Action change)
    {
        try
        {
            change();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The first error is the one to report. A part never carries a real file's name, and the next run deletes it.
        }
    }
}
