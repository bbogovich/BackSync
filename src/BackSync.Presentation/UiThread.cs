namespace BackSync.Presentation;

internal static class UiThread
{
    /// <summary>Does it on the thread of the user interface; at once when there is none, as in a test.</summary>
    public static void Do(this SynchronizationContext? context, Action action)
    {
        if (context is null)
        {
            action();
        }
        else
        {
            context.Post(_ => action(), null);
        }
    }
}
