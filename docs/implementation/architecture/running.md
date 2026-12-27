# Running by itself

Realizes A-RUN-1 in `src/BackSync.Core`, and the power of A-WIN-1 in `src/BackSync.Windows`; implements R-RUN-002 and
R-RUN-001.C6.

```mermaid
flowchart LR
  F[ChangeFinder] -->|Due| S[Scheduler]
  U[Update now] -->|Ask| S
  A[TaskCard: files in use] -->|TryAgain| S
  P[PlaceRegistry] -->|a place came back| S
  H[CheckpointSchedule] -->|when one is due| S
  B[IPower] -->|source or charge changed| S
  S -->|Turn| C[TaskCard] --> K[StoredTask.Run] --> E[SyncEngine]
  K -->|Begun, Ended| F
  C -->|the turn is disposed| S
```

| Symbol | What it does |
|---|---|
| `Scheduler` | decides which link runs next. It only gives leave; the run asks its questions as always |
| `Scheduler.Checkpoints.cs` | finds the [checkpoints that are due](checkpoints.md#when-they-run) at each look (R-CHK-002) |
| `Turn` | the leave to run one link. Its places are kept for it until it is disposed |
| `RunRequest` | what the user asked for: its turns, one after the other |
| `LinkUse` | what a run touches. `Excludes` says whether two runs may go on together |
| `Heartbeat` | passes on the progress of a run, and repeats the last one every second while nothing new comes (C7) |
| `IPower`, `WindowsPower` | mains or battery, the charge, and the request that the computer stays awake during a run |
| `AppSettings` | the pause, the switch for the battery, and the [other settings](settings.md), in [the store](store.md) |

## Which run comes next

1. What the user asked for, in that order. It interrupts nothing (C5).
2. What is due by itself: "Keep the same" before backups, because a backup should have what the other brought (C2), and
   checkpoints last.

Two runs go on together only when they belong to different tasks, share no drive and no network computer, and neither
writes a folder that the other reads or writes (C3). What has to wait keeps its place: nothing that would hold it up further starts before it. A
link that becomes due waits 2 seconds, so that places which come back together are put in the right order.
The [check of a drive](checking.md#giving-way-c7-c13) only reads, and so does [the preview](preview.md#giving-way-c6). These two turns are asked to give way when something else waits for their folders or drives.

A link that is told twice before it has run runs once. A due link whose places are not there is dropped, and `ChangeFinder` is
told that it did not start. A checkpoint is found again when its drive is back, because a place that comes back leads to a new look.

The rest of a run for files that were in use (`TryAgain`), in a task that runs on request, is kept instead, because the finder
does not know the task and nobody would ask again:

- While a place is away it sets no timer. `OnPlaceChanged` leads to the look that finds the place there; the link then waits
  the 2 seconds anew, so a drive that comes and goes starts nothing until it stays, and one run at most.
- While a place is there but its drive is being let go, it is looked at again every 10 seconds, because no event tells that the
  drive stays after all. Once the drive was let go it counts as away.
- When the run itself finds the place away before anybody noticed, `StoredTask.Run` asks for it again.
- A run that the user starts takes its place, also one that comes to nothing because the place is away.
- It is only in memory: after BackSync was closed, the files wait for the next run that the user starts.

A link whose start came to nothing otherwise, such as a card that is busy, is tried again after 10
seconds and holds up no other (C11).

The other work of a task takes a turn too: "Put them back" and removing the task. "Update everything now" and stopping the
app use `Scheduler.Hold`, so that nothing starts by itself in between (C5).

## When nobody is there to answer

- **No automatic run answers a question.** A held large change stays held, and the run finds it again without changing a file.
- **An unmatched link whose last run was held is not started by itself** (C9). It waits for the user.
- **No tight loop.** After a held run of a matched link the scheduler does not ask again by itself. The next run comes from
  [the finder](changes.md#when-a-full-scan-is-due): a noticed change, a place that comes back, or the next full scan.
  `Notifier` tells the same thing once a day.
- **A checkpoint that failed** waits a day, and one that was cut off an hour ([Checkpoints](checkpoints.md#when-they-run)).
- **A slow deletion** is added up over the runs of an hour, whoever started them (R-SAF-002). What goes more slowly is not asked about.
- **A drive that is being released** is not taken: the scheduler asks `DriveWork` first.

A task whose mode is "On request" is never started by itself, except to finish files that were in use. Tasks from earlier versions keep the mode they had.

## The pause (C6)

"Pause everything" is stored with its time, so it holds over a restart. A run in progress is finished, and "Update now" still
works. Nothing is watched meanwhile; "Continue" leads to a full scan. After 24 hours the user is reminded once.
A single task is paused apart from this, on [its page](app.md#the-page-of-a-task-scr-task-01), and without a reminder.

## The battery (R-RUN-001.C6)

While the computer runs on battery below 20 %, an automatic run leaves out each file of more than 100 MB. The link is run again when the
power is back or the switch is turned off. A checkpoint
is put off as a whole instead (R-CHK-002.C6). A run that the user started copies everything.

Between two folders kept the same, a "both" answer waits as a whole while either version is that large: nothing is copied or renamed, and
the question stays open with its answer. `SchedulerTests` test the rule with made-up power; `SyncRunTests` and `FileQuestionTests` test what
a two-way run leaves out.

While a run is going on and the computer is on mains power, it is asked not to go to sleep by itself (R-RUN-002.C8).

## What is known of Windows, and what is not

Read on learn.microsoft.com on 26 December 2026: the fields of `SYSTEM_POWER_STATUS`; the signatures of `PowerCreateRequest` and
`PowerSetRequest`, and the layout of `REASON_CONTEXT`; that a request does not keep a computer awake when the user puts it to sleep, and
that with Modern Standby on battery it ends 5 minutes after the time for sleep.

Not confirmed: the values of `PowerRequestSystemRequired` and `POWER_REQUEST_CONTEXT_VERSION`, and that Windows reports the charge passing
20 %. `WindowsPower` is only compiled. Points 120 to 127 of [the open checks](../open.md#not-yet-checked-on-windows) say what has
to be seen on Windows.
