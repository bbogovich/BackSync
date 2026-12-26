namespace BackSync.Presentation;

/// <summary>What is said about an error that nobody expected (DLG-HOME-02, R-UI-002.C6).</summary>
/// <param name="hasToStop">BackSync cannot go on after it.</param>
/// <param name="log">Where more is noted.</param>
public sealed class ErrorViewModel(Exception error, bool hasToStop, string log)
{
    public string Message { get; } = (hasToStop ? Texts.ErrorStopProblem : Texts.ErrorProblem).With();

    /// <summary>The raw text and number, only shown when asked for (UXR-GEN-003.C2).</summary>
    public string Details { get; } = string.Join('\n', [.. Lines(error), Texts.Format(Texts.ErrorLog, log)]);

    public string CloseText { get; } = hasToStop ? Texts.StopConfirm : Texts.ErrorClose;

    private static IEnumerable<string> Lines(Exception error)
    {
        for (var e = error; e is not null; e = e.InnerException)
        {
            yield return $"{e.GetType().Name} 0x{e.HResult:X8}: {e.Message}";
        }
    }
}
