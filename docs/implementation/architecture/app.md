# App

Realizes A-UI-1 in `src/BackSync` and `src/BackSync.Presentation`, and the single instance of A-WIN-1 in
`src/BackSync.Windows`; implements R-RUN-001.C2, C3, C4 and C7, and R-HLT-001 together with `LinkHealth` in
[the engine](engine.md#status-and-lateness-r-hlt-001). It also asks the questions of R-PLC-002 and shows what [the watcher](watching.md) finds.

| Symbol | What it does |
|---|---|
| `App` | puts the parts together. It ends only when told to, so closing the window ends nothing (C2) |
| `MainWindow` | Home (SCR-HOME-01) with one task. Closing hides it |
| `TrayIcon` | the icon, its tooltip and its menu (SCR-HOME-02), with the `NotifyIcon` of Windows Forms (ADR-1), which adds itself again when Windows restarts the taskbar (C7); it also shows the notifications that the backup is late and that a drive can be unplugged; a click opens Home or "Drives and places". The menu is filled when it opens, with one entry "Unplug …" for each connected drive |
| `StopDialog` | asks before the app ends (DLG-HOME-01) |
| `DriveDialog`, `DriveDialogViewModel` | "What is this drive?" (DLG-PLACE-01), in its three states |
| `PlacesWindow`, `PlacesViewModel` | "Drives and places" (SCR-PLACE-01), opened with a button on Home; Esc closes it. "Unplug" is described in [Unplugging](unplugging.md) |
| `HomeViewModel` | the status of the task, which is the most serious one of its destinations, the attention bar, the hourly look and the reminder, the progress and the command "Update now" for both the window and the icon; the tries again for files in use |
| `BackupLine` | one [destination](#several-destinations-r-bak-002) on Home: its status, the words, the sentence, and the one button that answers: make room, go on with the first run, or sign in to the NAS |
| `Texts` | every visible text, from `Texts.resx`; a test looks for the words that UXR-GEN-001 forbids |
| `SingleInstance` | a named event of the Windows session. A second start sets it and ends; the first then shows its window (C4) |

## Starting

`App` opens the store in `%LOCALAPPDATA%\BackSync` before it shows the window. What was found decides what Home shows:

| Store | Home |
|---|---|
| ready | the status from what is stored, the same as before the restart (SCR-HOME-01.E3, S13) |
| was damaged | the attention bar says so until BackSync is stopped (SCR-HOME-01.S6, R-DAT-001.C3) |
| written by a newer version, or cannot be opened | the attention bar says why, and nothing can be started (SCR-HOME-01.S7, R-DAT-001.C8) |

The error itself is never shown; it goes to the log, as does an unexpected error of a backup.

## The status (R-HLT-001)

```mermaid
flowchart LR
  C[clock: start, every hour, after sleep] --> V[HomeViewModel]
  R[end of a run] --> V
  V -->|Facts| B[StoredBackup] --> D[(store)]
  V -->|LinkFacts and the time| H[LinkHealth]
  H -->|LinkStatus| V
  V --> W[window]
  V -->|icon, ReminderDue| T[TrayIcon]
```

Nothing sets the status. `Show` works it out from the facts and the clock each time, with the words, the sentence and the
attention bar. `Start` begins the hourly look once the icon is there; `App` calls `Refresh` when Windows wakes up,
because timers stand still during sleep (C5).

- **A look that hangs.** Looking for a folder on a network may never end. The clock therefore first shows what is known
  with the new time, and starts no second look while one is going on (C9).
- **During a run** the order of ST-1.V1 stays: a late backup is still "Late", and `ProgressText` is a line of its own (C8).
- **The attention bar** names the original, the backup, the days and the next step when the backup is late (S12). If the
  store also has something to say, both are shown, one under the other.
- **The notification** says the same, at most once in 24 hours. The time is stored before it is shown, so a restart does not
  repeat it (C10); when storing fails, the user is told all the same, and it is remembered until BackSync ends. Windows
  allows 255 characters, so long folder names are shortened in the middle.
- **Errors.** Facts that cannot be read, and a run that throws, are a problem (C11). The error goes to the log.

After a restart the store knows how the last run ended and how many items it skipped, but not which; the sentence then
says that "Update now" shows the rest.

## Several destinations (R-BAK-002)

`HomeViewModel.Backups` has one `BackupLine` for each destination. With one, Home shows a single status. With several, each
line has its own icon and words, and the status of the task and the icon beside the clock are the most serious of them; of
equal ones, that with the oldest last success is worded.

- **The sentence and the button are in the line** of the drive they concern, and the button answers for it alone. Its
  folder is the help text of the button for Narrator.
- **During a run** each line gets its result as soon as its drive is done. A line that waits for its turn shows no sentence.
- **Late:** the attention bar names each late destination, and each has a notification and a time of its own.
- **A line stays the same object** until a destination is added, so that the keyboard focus is not lost.
- **An answer that cannot be carried out**, such as making room, is logged, and the run starts all the same.

The app has one destination until tasks can be set up; two were only seen in tests.

## Away (SCR-HOME-01.S8)

A folder that goes or comes back is noticed within about 30 seconds, mostly at once ([Arrivals and departures](watching.md));
Home then reads the facts again. The status is then "Away", grey with a moon as in ST-1,
unless a more serious one applies, and the sentence under it names the folder. For a locked drive, a refused sign-in and a
NAS that Windows blocks it says that instead, and what to do, and for a drive that was released, to connect it again; for the sign-in there is a button (I5). A folder that comes
back does not start a run: that is R-RUN-002.

## Asking about a drive (DLG-PLACE-01)

When the connected drives change, after each hourly look, at the start, after sleep and after each run `App` asks `DriveRegistry.Questions`, away from the
window's thread. A question found by the clock is shown once until BackSync is restarted; after a run it is shown again.
"Cancel" leaves it open. "Check again", for two drives that look alike, looks again and comes back while both are
connected; an answer that could not be carried out brings the dialog back and says so. As long as a question is open, the
status is "Needs you" (S14), except during a run.

Nothing opens the first state, for a new drive, yet: that needs the screens in which a folder or a drive is chosen.

## Skipped files

When a run skipped something, the sentence under the status names the first item and says what to
do (SCR-HOME-01.S10). When all are open in another program, or all lack room, it gives that reason; otherwise it gives the
possible ones: open in another program, a link, online only, or not allowed to be read. The words
cover files that could not be replaced or removed as well as those not copied. For open files it says that
BackSync tries again by itself, as long as it does. Names left out by a pattern are not mentioned (R-HLT-001.C7).

Names that Windows does not allow and files that are too large for the drive have a sentence of their own, because waiting
does not help (R-CPY-003.C1, C5). `BackupLine.Explain` puts up to three such sentences one under the other. For several
names it says what is wrong with the first.

## The first run into a folder that holds files (SCR-HOME-01.S11)

When the first run would replace or remove files in the backup, the status is "Needs you", blue with a question mark, in
the window and beside the clock. The sentence says how many files it concerns, that nothing has been changed, and where
they are kept for 30 days. The button (I4) passes the answer to `StoredBackup.Agree` and starts the run. "Update now"
without it asks again.

## Too little room (SCR-HOME-01.S9)

When the backup's drive has too little room for a run, the status is "Problem" and the sentence names the drive and the
missing amount. If the oldest set-aside files would make up for it, it adds how many and how large they are, and a button
deletes them and starts the run (R-CPY-002.C5). The offer is gone as soon as another run starts.

## Stopping (R-RUN-001.C3)

"Stop BackSync" asks first. Then the run is cancelled and the app waits, for at most 10 seconds, until the unfinished
copy is deleted. When Windows ends the session nothing is asked and the wait is at most 4 seconds, because Windows
allows about 5.

## Threads

The watcher looks on threads of the pool. What it tells returns to the window's thread before anything is drawn, and Home
reads its facts on another one.

The backup runs on a thread of the pool (A-UI-1.K2). Progress returns to the window's thread, once for each whole percent.
The timer of the tries again posts to the window's thread too, which then starts a run like "Update now" does.

A second timer in `App` asks `StoredBackup` every hour, first after a minute, to delete set-aside files whose days are
over. It does so once a day for each destination, when it is present; each run asks as well. An error goes to the log.
