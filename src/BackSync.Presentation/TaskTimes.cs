using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>When a task runs: by itself, only on request, or, for checkpoints, each time so much time has passed.</summary>
public sealed record TaskTime(TaskMode Mode, RepeatEvery? Repeat = null);

/// <summary>The times that can be chosen for a task (DLG-SETUP-03.E2, SCR-TASK-01.E7).</summary>
internal static class TaskTimes
{
    /// <summary>What can be chosen for a purpose. The first is chosen until the user takes another.</summary>
    public static Choices<TaskTime> For(TaskPurpose purpose, Action? changed)
    {
        Choices<TaskTime> times = new(changed, Offered(purpose));
        times.Chosen = times.Items[0];
        return times;
    }

    public static TaskTime Of(SyncTask task) => task.Purpose != TaskPurpose.Checkpoint ? new(task.Mode)
        : task is { Mode: TaskMode.Automatic, Repeat: { } repeat } ? new(TaskMode.Automatic, repeat) : new(TaskMode.OnRequest);

    /// <summary>What the time of a task is called.</summary>
    public static string NameOf(SyncTask task) => Offered(task.Purpose).First(t => t.Time == Of(task)).Name;

    // Only when asked is the first for checkpoints: each is a full copy, and nothing fills a drive unless it was chosen.
    private static (TaskTime Time, string Name, string? About)[] Offered(TaskPurpose purpose) => purpose == TaskPurpose.Checkpoint
        ?
        [
            (new(TaskMode.OnRequest), Texts.SetupOnRequest, Texts.SetupCheckpointAsked),
            (new(TaskMode.Automatic, RepeatEvery.Week), Texts.SetupEveryWeek, Texts.SetupEveryWeekAbout),
            (new(TaskMode.Automatic, RepeatEvery.Month), Texts.SetupEveryMonth, Texts.SetupEveryMonthAbout),
            (new(TaskMode.Automatic, RepeatEvery.Quarter), Texts.SetupEveryQuarter, Texts.SetupEveryQuarterAbout),
        ]
        :
        [
            (new(TaskMode.Automatic), Texts.SetupAutomatic, Texts.SetupAutomaticAbout),
            (new(TaskMode.OnRequest), Texts.SetupOnRequest, Texts.SetupOnRequestAbout),
        ];
}
