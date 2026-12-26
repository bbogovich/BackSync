namespace BackSync.Presentation.Tests;

/// <summary>R-UI-002.C6 (DLG-HOME-02): what is said about an error that nobody expected.</summary>
public class ErrorViewModelTests
{
    private static readonly Exception Error = new InvalidOperationException("0x80070005");

    [Fact]
    public void ItSaysWhatToDoAndKeepsTheRawTextUnderTheDetails()
    {
        var goesOn = new ErrorViewModel(Error, hasToStop: false, "/data/backsync.log");
        var stops = new ErrorViewModel(Error, hasToStop: true, "/data/backsync.log");

        Assert.Equal((Texts.ErrorProblem.With(), Texts.ErrorClose), (goesOn.Message, goesOn.CloseText));
        Assert.Equal((Texts.ErrorStopProblem.With(), Texts.StopConfirm), (stops.Message, stops.CloseText));
        Assert.All([goesOn, stops], e =>
        {
            Assert.DoesNotContain("0x80070005", e.Message, StringComparison.Ordinal);
            Assert.Contains("0x80070005", e.Details, StringComparison.Ordinal);
            Assert.Contains(nameof(InvalidOperationException), e.Details, StringComparison.Ordinal);
            Assert.Contains("/data/backsync.log", e.Details, StringComparison.Ordinal);
        });
    }
}
