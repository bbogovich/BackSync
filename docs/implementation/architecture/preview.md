# Show me first

What a run would do now, from the plan of the run itself, before anything is changed (A-CORE-1.P3, R-RUN-003, DLG-TASK-01,
SCR-TASK-01.E4). Nothing here was tried on Windows yet: [points 192 to 199](../open.md).

| Part | What it does |
|---|---|
| `SyncEngine.Look`, for a backup and for a two-way sync | from two scans to the plan, and to what the user has to be asked first. The run and the preview both call it |
| `SyncEngine.PreviewBackup`, `PreviewSync` | scan, `Look`, and put the plan into words of `RunPreview` |
| `RunPreview`, `PreviewStep`, `PreviewRoom` | the steps in the order of the run, what is skipped and why, the files in question, the room, or the question that comes first |
| `StoredTask.Preview` | one destination after the other, with its turn and its `DriveJob`; `RuleOf`, `MatchOf` and `FirstOf` give the run and the preview the same input |
| `PreviewViewModel`, `PreviewPart`, `PreviewRow` | the texts, the counts, the list and its filter, prepared away from the window's thread |
| `PreviewDialog` | the dialog; `App.ShowPreview` opens it, and runs the task after "Do this now" |

## One plan (C1)

A run is: scan, `Look`, ask or go on, delete leftovers, check the room, carry the plan out. `Look` was the middle of `RunBackup` and
`RunSync` and was taken out of them without a change to what they do. It has these parts that must not differ: reading the files of a first run,
the planner with its baseline, the first match with its longer keeping, and the look for large changes.

What a run writes at that point stayed in the run: that a match has to be done again, the large change that waits, and the emptied baseline.
`LargeChangeCheck.IsAgreed` says whether an answer covers the changes; `MayGoAhead` of the run asks the same and remembers what it finds.

The test runs 3,000 random cases for a backup and as many for a two-way sync, each with a run directly after the preview, and compares
the calls that the run makes with the steps of the preview, the skipped files, the questions and the counts. Another test compares both folders and the database
byte by byte before and after a preview.

One thing is still written twice: a run finds out while it works that a folder cannot be removed because it holds something skipped. `PreviewSync` leaves
out such folders beforehand. The random test covers it.

## What it says instead of a list (C4)

When the run would stop at a question before it changes anything, the preview has the question and its files, and no steps. A file with two
versions is different: the run goes on without it, so it is one row, "Ask about", among the others.

"Do this now" is the "Update now" of the card. It scans and plans again (C3) and has no memory of the preview, so it asks what there is to ask.

## What it cannot know (C5)

- **New files of the same size on both sides** of a two-way sync, after the first match. Only the run reads them. They are "Compare".
- **Files that are open in another program**, cannot be read, or fail while they are copied. A scan opens no file.
- **What changes after the look.** The dialog says that the run looks again.
- **The room when several destinations are on one drive**: each is looked at for itself. The room is the most that is needed, as the run counts it.

Before the first match the files of equal size are read, as in the run, because the question depends on it. That can take long; the dialog counts them.

## Giving way (C6)

The look takes a turn from [the scheduler](running.md), in the way of the [check of a drive](checking.md#giving-way-c7-c13): two reading
turns keep out of each other's way, and a run that waits for a folder or its drive makes it give way. The folders may be others after that run, so the look at
this destination begins again, and what it has read is lost. A run that comes again and again can hold it up for long; "Stop" is there for that.
When the drive is to be [unplugged](unplugging.md) it ends, and the dialog says that the folder is away.
Closing the dialog ends it too.
