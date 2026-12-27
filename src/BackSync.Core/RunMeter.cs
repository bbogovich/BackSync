namespace BackSync.Core;

/// <summary>Counts what a run has done, and reports it.</summary>
internal sealed class RunMeter
{
    private readonly IProgress<RunProgress>? _progress;
    private readonly int _total;
    private readonly long _totalBytes;
    private int _done;
    private long _doneBytes;
    private string? _file;

    public RunMeter(IProgress<RunProgress>? progress, int total, long totalBytes)
    {
        (_progress, _total, _totalBytes) = (progress, total, totalBytes);
        Report(0);
    }

    /// <summary>The work on a file begins.</summary>
    public void Begin(string file)
    {
        _file = file;
        Report(0);
    }

    /// <summary>So much of the file is copied.</summary>
    public void Copied(long bytes) => Report(bytes);

    /// <summary>The file is done, or was left as it is.</summary>
    /// <param name="bytes">What was planned for it.</param>
    public void End(long bytes)
    {
        _file = null;
        _done++;
        _doneBytes += bytes;
        Report(0);
    }

    // A file can have grown since it was listed.
    private void Report(long ofFile) =>
        _progress?.Report(new RunProgress(_done, _total, Math.Min(_doneBytes + ofFile, _totalBytes), _totalBytes, _file));
}
