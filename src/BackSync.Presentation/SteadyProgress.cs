using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Reports at once: when a whole percent more is done, and every second (R-RUN-002.C7).</summary>
internal sealed class SteadyProgress(Action<RunProgress> show, TimeProvider time) : IProgress<RunProgress>
{
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(1);

    private int _percent = -1;
    private long _last;

    public void Report(RunProgress value)
    {
        var percent = value.Total == 0 ? 0 : (int)(100 * TaskCard.PartOf(value));
        if (percent != _percent || time.GetElapsedTime(_last) >= Longest)
        {
            (_percent, _last) = (percent, time.GetTimestamp());
            show(value);
        }
    }
}
