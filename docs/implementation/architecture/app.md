# App

Realizes A-UI-1 in `src/BackSync` and `src/BackSync.Presentation`, and the single instance of A-WIN-1 in
`src/BackSync.Windows`; implements R-UI-001, R-UI-002, R-RUN-001.C1 (with [Installing](installing.md)), C2, C3, C4, C6 and C7, the texts and controls of R-RUN-002, and R-HLT-001 together with `LinkHealth` in
[the engine](engine.md#status-and-lateness-r-hlt-001). It also asks the questions of R-PLC-002 and shows what [the watcher](watching.md) finds.

| Symbol | What it does |
|---|---|
| `App` | puts the parts together. It ends only when told to, so closing the window ends nothing (C2). It writes the [copies of the settings](settings.md#the-copy-on-a-drive-c4-c9) every 30 seconds. It is one class in four files: `App.xaml.cs` has the fields, the start, the end, the return from sleep, unexpected errors and the text size; `App.Composition.cs` opens the store and wires up what is behind the windows (`Remember`, `Watch`, drives and the sign-in); `App.Dialogs.cs` opens the windows and dialogs and acts on their answers, also from a click on a notification; `App.Program.cs` shows the dialogs for [installing and removing](installing.md) |
| `MainWindow` | Home (SCR-HOME-01) with a card for each task, or the empty state; in its place the page of a task, "Get files back", "History" or the settings. Closing hides it |
| `TrayIcon` | the icon, its tooltip and its menu (SCR-HOME-02), with the `NotifyIcon` of Windows Forms (ADR-1), which adds itself again when Windows restarts the taskbar (C7); it also shows what `Notifier` hands it, and passes a click back. The menu is filled when it opens, with one entry "Unplug …" for each connected drive, and has "Pause everything" or "Continue" |
| `StopDialog` | asks before the app ends (DLG-HOME-01) |
| `DriveDialog`, `DriveDialogViewModel` | "What is this drive?" (DLG-PLACE-01), in its three states |
| `PlacesWindow`, `PlacesViewModel` | "Drives and places" (SCR-PLACE-01), opened with a button on Home; Esc closes it. "Unplug" is described in [Unplugging](unplugging.md), "Check this drive" in [Checking a drive](checking.md) |
| `HomeViewModel` | the cards of all tasks, the most serious status of them for the icon, the attention bar, the questions about files, and "Update now" of the menu, which runs one task after the other |
| `TaskCard` | one task on Home: its status, which is the most serious one of its destinations, the hourly look, what there is to [notify](#notifications-r-ui-002c3-c4), the progress, its "Update now", and the tries again for files in use |
| `TaskView`, `TaskViewModel` | [the page of a task](#the-page-of-a-task-scr-task-01) (SCR-TASK-01). `TaskChangeViewModel` is its form for changes, `TaskDriveViewModel` the one for another drive, `SkippedFile` a row of the list |
| `PreviewDialog`, `PreviewViewModel` | ["Show me first"](preview.md) (DLG-TASK-01), opened from the page of a task |
| `RestoreView`, `RestoreViewModel` | ["Get files back"](checkpoints.md#what-changed-since-r-rst-001) (SCR-REST-01), with [putting back](restore.md), opened from Home or from a checkpoint on the page of a task |
| `HistoryView`, `HistoryViewModel`, `HistoryTexts` | ["History"](history.md) (SCR-HIST-01), opened from Home |
| `DriveChecksViewModel`, `DriveCheckViewModel` | the [check of a drive](checking.md), on its card in "Drives and places" and in "History" |
| `Tables`, `TextColumn` | hands the wheel on to the page when a table inside it has nothing to scroll; a column with a text that wraps |
| `UiThread` | does something on the thread of the window, or at once in a test |
| `SettingsView`, `SettingsViewModel` | [settings](settings.md) (SCR-SET-01): days for new tasks, files to leave out, the [battery](running.md#the-battery-r-run-001c6), and the ways to the two dialogs. Also the switch for [starting with Windows](installing.md#starting-with-windows) (E1) |
| `LoadSettingsDialog`, `AboutDialog` | [loading the settings of another computer](settings.md#loading-c5-c6-c10-to-c12) (DLG-SET-01), and [version, licences and report](settings.md#the-report-c13) (DLG-SET-02) |
| `ProgramDialog`, `ProgramViewModel` | [installing, updating and removing](installing.md) (DLG-SET-03, DLG-SET-04) |
| `ProblemView` | an icon and a sentence about what went wrong; three windows share it |
| `SetupDialog`, `SetupViewModel`, `SetupFolder` | [setting up a task](#setting-up-a-task-r-ui-001) (DLG-SETUP-01 to 05) |
| `FolderView`, `FolderFinder` | the control that chooses one folder and says what was found about it, and the look behind it; the setup and the page of a task share both |
| `KeepDaysView` | the control that chooses how long changed and deleted files are kept, with the warning about it; the setup and the page of a task share it |
| `MatchView`, `MatchDialog`, `MatchViewModel` | [both folders contain files](#both-folders-contain-files-dlg-setup-04) (DLG-SETUP-04), as a step of the setup or in a window of its own |
| `BackupLine` | one [destination](#several-destinations-r-bak-002) on Home: its status, the words, the sentence, and the one button that answers: make room, go on with the first run, see a large change, or sign in to the NAS |
| `LargeChangeDialog`, `LargeChangeViewModel` | "An unusually large change" (DLG-SAFE-02), for one [destination](#a-large-change-dlg-safe-02) |
| `FileQuestionsDialog`, `FileQuestionsViewModel` | "Budget.xlsx has two versions" (DLG-SAFE-01), for [all files that wait](#files-with-two-versions-dlg-safe-01) |
| `Texts`, `ProblemText` | every visible text, from `Texts.resx`; see [Texts](#texts-r-ui-002c1-c2) |
| `LiveText` | has Narrator told of a text that changes while the user is elsewhere, and of a new status but not each step of progress |
| `TaskTexts`, `SizeText`, `Choices`, `RelayCommand` | the words for a task's purpose and days, sizes in words, a set of choices of which one is taken, and a command behind a button |
| `Notification`, `Notifier` | what may be told beside the clock, and one after the other |
| `ErrorDialog`, `ErrorViewModel` | "Something went wrong" (DLG-HOME-02), for an [unexpected error](#unexpected-errors-r-ui-002c6-c7) |
| `SingleInstance` | a named event of the Windows session. A second start sets it and ends; the first then shows its window (C4). A start by Windows ends without that. A second event asks the first to end, for an [update or a removal](installing.md) |

## Starting

With `--install` or `--remove` only [that dialog](installing.md) is shown, and the store is not opened. With `--tray`, as Windows starts it, the window stays
closed, unless the store was damaged or cannot be used.

`App` opens the store in `%LOCALAPPDATA%\BackSync` before it shows the window. Once the icon is there it starts the hourly
looks, [the scheduler](running.md) and [the watcher](watching.md). What was found decides what Home shows:

| Store | Home |
|---|---|
| ready | the status from what is stored, the same as before the restart (SCR-HOME-01.E3, S13) |
| was damaged | the attention bar says so until BackSync is stopped (SCR-HOME-01.S6, R-DAT-001.C3) |
| written by a newer version, or cannot be opened | the attention bar says why, and nothing can be started (SCR-HOME-01.S7, R-DAT-001.C8) |

Home never shows the error itself; it is noted in the log, as is an unexpected error of a backup.

## Texts (R-UI-002.C1, C2)

`Texts.resx` is the only source of visible text. A problem is a `ProblemText` of three entries, `.What`, `.About` and
`.Do`, and `With` puts them together, so a message cannot be written without saying what it concerns and what to do.
`TextsTests` reads the whole catalogue and fails on a word that UXR-GEN-001 forbids or on a missing part. `ScreensTests`
reads the XAML files and fails on a text written there, on a control without a name, and on a fixed font size.

The log and the console program `tools/BackSync.Drives` are not part of the catalogue.

## Notifications (R-UI-002.C3, C4)

`Notification.Kind` has the kinds of UXR-GEN-004, with the reminder to check a drive, and the reminder of a long pause (SCR-HOME-01.E6), so nothing else can be told.

| Kind | Told when | A click opens |
|---|---|---|
| `Question` | a run left questions (one notification for all of them), the first run waits for an answer, a large change is held, or a drive has to be identified while the window is closed or minimised | the dialog about the drive, the large change or the files, at the first file of the run; otherwise Home |
| `LateOrProblem` | a backup is late, or could not be finished | Home |
| `CaughtUp` | a backup that was away is up to date again | Home |
| `CanBeUnplugged` | Windows has released a drive | "Drives and places" |
| `Paused` | everything has been paused for 24 hours, once for each pause | Home |
| `NotChecked` | a drive or NAS was not [checked](checking.md#the-reminder-c6) for 6 months, once until it was checked | "Drives and places" |

- **One after the other.** Windows does not tell which notification was clicked. `Notifier` therefore shows the next one
  10 seconds after the one before, and a click belongs to the one shown last.
- **Once a day** for the same thing. This is kept in memory only, so a restart can repeat it; only the time of the late
  reminder is stored (R-HLT-001.C10).
- **Questions about files** open their dialog. If none is open any more, only Home opens.

## Unexpected errors (R-UI-002.C6, C7)

`App.CatchErrors` is the first thing that runs. An error on the window's thread, or of a task that nobody waited for, is noted and shown, and BackSync goes on;
before the icon exists, and for an error on another thread that .NET does not let go on, it says that it has to stop.
A further error while the dialog is open is only noted, unless BackSync has to stop. When the dialog itself fails, a plain
message box is shown instead.

The dialog can show the text of the error under "Technical details". [The log](store.md) does not hold it.

In a debug build the start argument `--fail` causes such an error, for R-UI-002.TC-M1.

## Access and text size (R-UI-002.C5)

Every control has a name for Narrator, and the state is always an icon and a word. The windows use the colours of Windows,
so a contrast theme applies. The font sizes are three resources in `App.xaml`; `App` multiplies them by
`UISettings.TextScaleFactor` at the start and whenever Windows reports a change. The dialogs scroll when they do not fit the
screen. The icons keep their size.

## The status (R-HLT-001)

```mermaid
flowchart LR
  C[clock: start, every hour, after sleep] --> V[TaskCard]
  R[end of a run] --> V
  V -->|Facts| B[StoredTask] --> D[(store)]
  V -->|LinkFacts and the time| H[LinkHealth]
  H -->|LinkStatus| V
  V --> W[window]
  V -->|icon| T[TrayIcon]
  V -->|Notification| N[Notifier] --> T
```

Nothing sets the status. `Show` works it out from the facts and the clock each time, with the words, the sentence and the
attention bar. `Start` begins the hourly look once the icon is there; `App` calls `Refresh` when Windows wakes up,
because timers stand still during sleep (C5).

- **A look that hangs.** Looking for a folder on a network may never end. The clock therefore first shows what is known
  with the new time, and starts no second look while one is going on (C9).
- **During a run** the order of ST-1.V1 stays: a late backup is still "Late", and `ProgressText` is a line of its own (C8).
- **The attention bar** names the original, the backup, the days and the next step when the backup is late (S12). If the
  store also has something to say, both are shown, one under the other.
- **The notification** that a backup is late says the same, at most once in 24 hours. The time is stored before it is shown, so a restart does not
  repeat it (C10); when storing fails, the user is told all the same, and it is remembered until BackSync ends. Windows
  allows 255 characters, so long folder names are shortened in the middle.
- **Errors.** Facts that cannot be read, and a run that throws, are a problem (C11). The error goes to the log.

After a restart the store knows how the last run ended and how many items it skipped, but not which; the sentence then
says that "Update now" shows the rest.

## Several destinations (R-BAK-002)

`TaskCard.Backups` has one `BackupLine` for each destination. With one, Home shows a single status. With several, each
line has its own icon and words, and the status of the task and the icon beside the clock are the most serious of them; of
equal ones, that with the oldest last success is worded.

- **The sentence and the button are in the line** of the drive they concern, and the button answers for it alone. Its
  folder is the help text of the button for Narrator.
- **During a run** each line gets its result as soon as its drive is done. A line that waits for its turn shows no sentence.
- **Late:** the attention bar names each late destination, and each has a notification and a time of its own.
- **A line stays the same object** until a destination is added, so that the keyboard focus is not lost.
- **An answer that cannot be carried out**, such as making room, is logged, and the run starts all the same.

The setup of a backup can take several, and [the page of the task](#the-page-of-a-task-scr-task-01) can add one.

## Away (SCR-HOME-01.S8)

A folder that goes or comes back is noticed within about 30 seconds, mostly at once ([Arrivals and departures](watching.md));
Home then reads the facts again. The status is then "Away", grey with a moon as in ST-1,
unless a more serious one applies, and the sentence under it names the folder. For a locked drive, a refused sign-in and a
NAS that Windows blocks it says that instead, and what to do, and for a drive that was released, to connect it again; for the sign-in there is a button (I5). A folder that comes
back starts a run of an automatic task ([Running by itself](running.md)).

## Setting up a task (R-UI-001)

```mermaid
flowchart LR
  P[Purpose] --> F[Folders] -->|both hold files| M[Comparison] --> T[Times] --> S[Summary]
  F --> T
  S -->|Start| X[TaskSetup.Start] -->|stored| C[TaskCard on Home] --> R[first run]
  X -->|refused| F
```

`SetupDialog` is one window for all steps; `SetupViewModel.Step` picks the template. The rules are in
[`TaskSetup`](places.md#setting-up-a-task-tasksetup); the view model only asks it, on a thread of the pool, and words the answers.

- **Nothing is written before "Start".** The name of a drive that the user gives with "Name this drive…" is kept in the dialog
  until then. When "Start" has stored it and fails later, the drive stays known (C6).
- **A folder is looked at after each change:** first whether it can be used, then its size and what does not fit. A look that is
  overtaken by a newer one is stopped, and what it found is dropped. Next is off meanwhile (C4).
- **A path** is taken with Enter or when the box loses the focus. "Choose…" opens the folder picker of Windows at the
  chosen place, or puts the focus into the box for a network path (C7).
- **"Start" checks everything again.** A refusal leads back to the folders, with the reason at the folder it concerns.
- **After "Start"** the card appears on Home. An automatic task runs at once; the answer to the comparison goes to
  that run. Later runs of it start [by themselves](running.md).
- **A checkpoint** offers "Only when I ask", which is set beforehand, "Every week", "Every month" and "Every 3 months" (`TaskTimes`). It asks for
  no reminder time and no days to keep. "Start" saves the first one at once ([Checkpoints](checkpoints.md)).

`App.Remember` makes one `StoredTask` and one `TaskCard` for each task in the store. The app makes no task by itself. A
task that an earlier version made, in `%USERPROFILE%\BackSync`, is one like any other; its folders and markers stay as they are.

## Both folders contain files (DLG-SETUP-04)

`MatchViewModel` shows the `MatchComparison` of the engine. No choice is made for the user. The dates are buttons that open the
version, so they can be reached with the keyboard.

The text names the task's days, but 30 at least (`SetAsideRule.AtLeastThirty`), because what the match replaces is kept that long
even with "Do not keep them".

The answer is kept in memory for the first run. When it was not used up, for example because BackSync was restarted, the next
run asks again: the status is "Needs you", and "Choose…" on Home opens the same view in `MatchDialog`.

## The page of a task (SCR-TASK-01)

A click on a card, or "Show details" on it, opens the page in the window of Home; "Back" leads to Home. It shows what the task
does and when (E1), the status, each folder with whether it is connected, its last update and its reminder time (E2), and the
files that the last run left as they were, each with the reason and what to do (E5). "Update now", which is "Stop" during a run,
is the button of the card (E3). "Show me first" (E4) opens [the preview](preview.md); a checkpoint task has none. The names of skipped files are not stored: after a restart the page only says that there were some.

- **Changing** the name, the mode, the reminder times and the days to keep applies with "Save". Fewer days to keep says beforehand what it does to files that are kept now.
- **Another drive** (a backup only) is checked like a destination in the setup, and nothing is written before "Add". An automatic
  task then gets a full scan by itself.
- **Pausing one task** holds back its automatic runs. It is stored with the task, apart from "Pause everything".
- **Removing** asks first, stops the run, waits for its turn, then forgets the task (`IStore.RemoveTask`). No file is touched on either side: the copies, the markers and what was set aside stay.
- **Checkpoints** (E6) are looked for on another thread, and again after a run and when a place comes or goes. "Delete…" asks in the page, and
  "Get files back" opens the comparison with that checkpoint.
  Their form for changes has the name and how often one is saved.

A change that cannot be saved is said on the page, and everything stays as it was.
What the page lacks is under [Not built yet](../open.md#not-built-yet).

## Asking about a drive (DLG-PLACE-01)

When the connected drives change, after each hourly look, at the start, after sleep and after each run `App` asks `DriveRegistry.Questions`, away from the
window's thread. A question found by the clock or after an automatic run is shown once until BackSync is restarted; after a run that the user started it is shown again.
"Cancel" leaves it open. While the window is closed or minimised the dialog does not open by itself: a notification tells of the
question, and a click on it, or opening the window, brings the dialog. "Check again", for two drives that look alike, looks again and comes back while both are
connected; an answer that could not be carried out brings the dialog back and says so. As long as a question is open, the
status is "Needs you" (S14), except during a run.

The first state, for a new drive, opens with "Name this drive…" in [the setup](#setting-up-a-task-r-ui-001).

## Skipped files

When a run skipped something, the sentence under the status names the first item and says what to
do (SCR-HOME-01.S10). When all are open in another program, or all lack room, it gives that reason; otherwise it gives the
possible ones: open in another program, a link, online only, or not allowed to be read. The words
cover files that could not be replaced or removed as well as those not copied. For open files it says that
BackSync tries again by itself, as long as it does. Names that are [left out](settings.md#files-to-leave-out-r-scn-001c3-c8-c10) are not mentioned (R-HLT-001.C7).

Names that Windows does not allow and files that are too large for the drive have a sentence of their own, because waiting
does not help (R-CPY-003.C1, C5), and so have files that wait for mains power, because nothing needs to be done. `BackupLine.Explain` puts up to three such sentences one under the other. For several
names it says what is wrong with the first.

## The first run into a folder that holds files (SCR-HOME-01.S11)

When the first run would replace or remove files in the backup, the status is "Needs you", blue with a question mark, in
the window and beside the clock. The sentence says how many files it concerns, that nothing has been changed, and for how
long they are kept, which is the task's own days. The button (I4) passes the answer to `StoredTask.Agree` and starts the run. "Update now"
without it asks again.

## A large change (DLG-SAFE-02)

When a run is held for a [large change](engine.md#large-changes-r-saf-002), the status is "Needs you" and the sentence
gives the numbers (SCR-HOME-01.S15). "See what changed…" in the line and in the attention bar, and a click on the
notification, open the dialog. "Leave everything as it is" is the default and cancel button and has the focus.

- **Go ahead** passes the change that is shown to `StoredTask.Agree` and starts the run.
- **Put them back** runs `StoredTask.PutBack`, then the task. When files could not be put back, Home says how many
  and names one, and all of them are in the log.
- **During a run** an answer waits for the end of the run.
- **After a restart** the store knows that files wait, but not how many are concerned now. Home says so without a number and
  without the button until the hourly look, or "Update now", has found them.
- **After an answer** `Notifier` forgets the question, so that a new large change is told at once and not the next day.

`OptionalButton` in `App.xaml` is the style of every button that is there only when it has a text. A button that is there
only while a yes or no of its model is yes binds its visibility through `WhenTrue`, the one converter in `App.xaml`.

`Dialog` in `App.xaml` has the colours and the greatest height of a dialog. `PreviewDialog` and `LargeChangeDialog` use it; the
others still say so themselves. The text size stays on each window.

What is not there while it has nothing to show takes one of two styles of `App.xaml`: `GoneWithoutContent`, for a
control whose content is null (the optional buttons and forms, and "do the same for all" in the dialog about files), and
`GoneWithoutTag`, for an element whose `Tag` is null (the attention bar and the paused bar, whose `Tag` is bound to their
text).

A text that is there only when it has something to say takes `OptionalText` of `App.xaml`, which collapses it while its
`Text` is empty or null; `WhenThere` in `PlacesWindow` is based on it and sets only a smaller margin.

## Files with two versions (DLG-SAFE-01)

```mermaid
flowchart LR
  N[Notification or attention bar] --> O[HomeViewModel.OpenFilesAsync] --> L[WaitingFiles.Look] --> D[Dialog]
  D -->|answer| A[WaitingFiles.Answer] -->|taken| X[Next file, or close]
  A -->|a version has changed| D
```

Home counts the files that wait from [the store](store.md) alone, without looking for them. The attention bar opens a large
change first. The dialog works with [`WaitingFiles`](engine.md#files-in-question-r-saf-001), away from the thread of the window.

- **Nothing is recommended** (R-SAF-001.C8): both versions use one template, no button is the default, and the focus starts on
  the title. A test reads this from the XAML.
- **It looks again** every 5 seconds. A version that has changed is refreshed and marked, and an answer to the old one is
  refused. The mark stays until the dialog is closed. What was found before an answer is thrown away.
- **"Do the same for the other files"** goes only to questions of the same kind of the same link, because elsewhere the
  answer means something else. "Keep the file" keeps it on whichever side has it. Files that have changed stay open.
- **"Open"** copies the version to `Opened` in BackSync's data folder, read-only, and starts the program for it. The copies are
  deleted when BackSync starts; one that is still open stays until the next time.
- **An answer is only remembered**, and a run of the task it belongs to starts, which carries it out.
- **For how long** the version that was not chosen can be brought back is said under the versions: the task's days, but 30 at
  least, as in the first match.

## Too little room (SCR-HOME-01.S9)

When the backup's drive has too little room for a run, the status is "Problem" and the sentence names the drive and the
missing amount. If the oldest set-aside files would make up for it, it adds how many and how large they are, and a button
deletes them and starts the run (R-CPY-002.C5). The offer is gone as soon as another run starts.

## Stopping (R-RUN-001.C3)

"Stop BackSync" asks first. From then on nothing starts by itself. Then the run is cancelled and the app waits, for at most 10 seconds, until the unfinished
copy is deleted. An update or a removal ends BackSync the same way, without the question. When Windows ends the session nothing is asked and the wait is at most 4 seconds, because Windows
allows about 5.

## Threads

The watcher looks on threads of the pool. What it tells returns to the window's thread before anything is drawn, and Home
reads its facts on another one.

The backup runs on a thread of the pool (A-UI-1.K2). Progress returns to the window's thread, once for each whole percent.
A run that starts by itself, and a try again, comes from the scheduler on any thread; `App` hands it to the card on the window's thread.

A second timer in `App` asks each `StoredTask` every hour, first after a minute, to delete set-aside files whose days are
over. It does so once a day for each folder of the task, on both sides, when it is present; each run asks as well. An error goes to the log.
