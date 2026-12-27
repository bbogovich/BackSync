namespace BackSync.Core;

/// <summary>What the user has decided about a file (M-QUE-1.F7). The names are part of the store's layout.</summary>
public enum FileAnswer
{
    /// <summary>Side A's version goes to both sides.</summary>
    First,

    /// <summary>Side B's version goes to both sides.</summary>
    Second,

    /// <summary>Side A's version keeps the name, and side B's gets a new one. Only for two files.</summary>
    Both,

    /// <summary>The version that is left goes as well. Only for a file that one side has no more.</summary>
    Delete,
}

/// <summary>A question about a file, from the run that raised it until it is settled (M-QUE-1).</summary>
/// <param name="Id">Another one as soon as a side has changed, so that an answer only counts for what was shown (R-SAF-001.C5).</param>
/// <param name="Asked">What each side held. The size of a folder is that of all files in it, and its time the latest.</param>
/// <param name="Answer">What the user has decided, until a run has carried it out (C6).</param>
public sealed record OpenQuestion(Guid Id, Guid LinkId, SyncQuestion Asked, DateTime RaisedUtc, FileAnswer? Answer = null);
