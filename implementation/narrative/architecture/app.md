# App

Realizes A-UI-1 in `src/BackSync` and `src/BackSync.Presentation`, and the single instance of A-WIN-1 in
`src/BackSync.Windows`; implements R-RUN-001.C2, C3, C4 and C7.

| Symbol | What it does |
|---|---|
| `App` | puts the parts together. It ends only when told to, so closing the window ends nothing (C2) |
| `MainWindow` | Home (SCR-HOME-01) with one task. Closing hides it |
| `TrayIcon` | the icon, its tooltip and its menu (SCR-HOME-02), with the `NotifyIcon` of Windows Forms (ADR-1), which adds itself again when Windows restarts the taskbar (C7) |
| `StopDialog` | asks before the app ends (DLG-HOME-01) |
| `HomeViewModel` | the status, its words, the progress and the command "Update now" for both the window and the icon; the tries again for files in use, and the one button that answers: make room, or go on with the first run |
| `Texts` | every visible text, from `Texts.resx`; a test looks for the words that UXR-GEN-001 forbids |
| `SingleInstance` | a named event of the Windows session. A second start sets it and ends; the first then shows its window (C4) |

## Starting

`App` opens the store in `%LOCALAPPDATA%\BackSync` before it shows the window. What was found decides what Home shows:

| Store | Home |
|---|---|
| ready | "Not checked since BackSync started", with the time it was last up to date (SCR-HOME-01.E3) |
| was damaged | the attention bar says so until BackSync is stopped (SCR-HOME-01.S6, R-DAT-001.C3) |
| written by a newer version, or cannot be opened | the attention bar says why, and nothing can be started (SCR-HOME-01.S7, R-DAT-001.C8) |

The error itself is never shown; it goes to the log, as does an unexpected error of a backup.

## Away (SCR-HOME-01.S8)

When "Update now" finds a folder away, the status is "Away", grey with a moon as in ST-1, and the sentence under it
names the folder. The status changes only with the next "Update now"; nothing watches the folders yet.

## Skipped files

When a run skipped something, the sentence under the status names the first item and says what to
do (SCR-HOME-01.S10). When all are open in another program, or all lack room, it gives that reason; otherwise it gives the
possible ones: open in another program, a link, online only, or not allowed to be read. The words
cover files that could not be replaced or removed as well as those not copied. For open files it says that
BackSync tries again by itself, as long as it does. Names left out by a pattern are not mentioned (R-HLT-001.C7).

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

The backup runs on a thread of the pool (A-UI-1.K2). Progress returns to the window's thread, once for each whole percent.
The timer of the tries again posts to the window's thread too, which then starts a run like "Update now" does.

A second timer in `App` asks `StoredBackup` every hour, first after a minute, to delete set-aside files whose days are
over. It does so once a day, when the backup is present; each run asks as well. An error goes to the log.
