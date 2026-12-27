namespace BackSync.Presentation;

/// <summary>Numbers of days to choose from.</summary>
internal static class DayChoices
{
    // F-SAF-3.AC3; 0 for not at all
    private static readonly int[] Kept = [7, 30, 90, 0];

    /// <summary>For how long removed and replaced files are kept.</summary>
    public static Choices<int> Keep(Action changed, int now) =>
        Of(changed, Kept, now, d => TaskTexts.Kept(d, Texts.SetupDays, Texts.SetupKeepNot));

    /// <summary>A number that is not offered stays possible as long as it is the one in use.</summary>
    public static Choices<int> Of(Action changed, IEnumerable<int> offered, int now, Func<int, string> text)
    {
        var days = offered.Contains(now) ? offered : [now, .. offered];
        Choices<int> choices = new(changed, days.Select(d => (d, text(d), (string?)null)));
        choices.Choose(now);
        return choices;
    }
}
