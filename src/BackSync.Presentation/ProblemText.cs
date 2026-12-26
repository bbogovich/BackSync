namespace BackSync.Presentation;

/// <summary>
/// A message about a problem in its three parts (UXR-GEN-003.C1). "{about}" stands in the first for the second.
/// </summary>
/// <param name="What">What happened.</param>
/// <param name="About">Which file, drive or backup it is about.</param>
/// <param name="Do">What to do next.</param>
public sealed record ProblemText(string What, string About, string Do)
{
    /// <summary>The whole message, before the names are filled in.</summary>
    public string Text => $"{What.Replace("{about}", About, StringComparison.Ordinal)} {Do}";

    public string With(params object?[] values) => Texts.Format(Text, values);
}
