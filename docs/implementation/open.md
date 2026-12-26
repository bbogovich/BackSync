# Not built yet, and checks still open

The app is a walking skeleton. The definition, design and specification describe the target; this page says where the
code is behind them.

## Temporary

| Now | Until |
|---|---|
| One fixed task copies `%USERPROFILE%\BackSync\Original` to `%USERPROFILE%\BackSync\Backup`. Both are BackSync's own folders, so that no other file can be replaced. The original must be made by hand | tasks can be set up |
| "Update now" is on the card of Home | the task has its own screen (SCR-TASK-01) |
| After a start the status is "Not checked since BackSync started" (amber), because nothing is stored | results are stored; then the words of ST-1 apply |
| The app always opens its window when it starts | it starts with Windows (R-RUN-001.C1) |

## Not built yet

- R-RUN-001: C1 (start with Windows), C5 (measured with scheduling) and C6 (battery).
- R-BAK-001: C4 (removals), C7 (the question before the first run into a folder that holds files) and, of C6, the
  modified times of folders. Of TC-1, removals and setting aside are not tested; of TC-3, only the second part is.
- Setting aside: **a replaced file cannot be brought back yet** (R-CPY-002).
- Checking a copy after writing, checking for free room, and trying again.
- Files to leave out, the marker folder, and comparing with the state of the last run.
- The navigation, "Pause everything", "Unplug", notifications, settings and the assistant for a new task.

## Not yet checked on Windows

The code was written and compiled on macOS. The engine and the states of the window have automated tests; the window,
the icon, the dialog and the single instance have only been compiled. R-RUN-001.TC-M1 has not been run. To check:

1. Closing and minimising the window leave the icon, and a click on it opens the window (C2).
2. "Stop BackSync" asks, and during a large copy leaves no `.backsync-part` file (C3).
3. Signing out during a copy ends the app and leaves no `.backsync-part` file (C3).
4. A second start brings the window of the first to the front (C4).
5. Restarting Explorer brings the icon back (C7).
6. The icon is reached with Windows + B, and Enter opens the window (SCR-HOME-02.A1).
7. The window and the menu are sharp at 150% and readable in a contrast theme.
