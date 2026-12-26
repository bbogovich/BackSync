namespace BackSync.Core.Tests;

/// <summary>
/// A destination that fails after any number of bytes, as when its drive is pulled out: from then on nothing on it
/// can be changed, so what was written stays as it is. The number counts over all files; a write that does not fit
/// is cut off in the middle, and when all bytes fit, writing them through to the drive fails.
/// </summary>
internal sealed class FailingFiles(long failAfter) : DestinationFiles
{
    private long _left = failAfter;
    private bool _isGone;

    public override FileStream Create(string path)
    {
        Check();
        return new Stream(this, path);
    }

    public override void SetModified(string path, DateTime modifiedUtc)
    {
        Check();
        base.SetModified(path, modifiedUtc);
    }

    public override void Move(string from, string to, bool overwrite)
    {
        Check();
        base.Move(from, to, overwrite);
    }

    public override void Delete(string path)
    {
        Check();
        base.Delete(path);
    }

    private void Check()
    {
        if (_isGone)
        {
            throw new IOException("The drive is gone.");
        }
    }

    private void Fail()
    {
        _isGone = true;
        Check();
    }

    private sealed class Stream(FailingFiles files, string path)
        : FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1)
    {
        public override void Write(byte[] buffer, int offset, int count)
        {
            files.Check();
            base.Write(buffer, offset, (int)Math.Min(count, files._left));
            if (count > files._left)
            {
                files.Fail();
            }

            files._left -= count;
        }

        public override void Flush(bool flushToDisk)
        {
            if (flushToDisk)
            {
                files.Fail();
            }

            base.Flush(flushToDisk);
        }
    }
}
