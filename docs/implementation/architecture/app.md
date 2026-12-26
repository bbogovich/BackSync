# App

Realizes A-UI-1 in `src/BackSync` and `src/BackSync.Presentation`, and the single instance of A-WIN-1 in
`src/BackSync.Windows`; implements R-RUN-001.C2, C3, C4 and C7.

| Symbol | What it does |
|---|---|
| `App` | puts the parts together. It ends only when told to, so closing the window ends nothing (C2) |
| `MainWindow` | Home (SCR-HOME-01) with one task. Closing hides it |
| `TrayIcon` | the icon, its tooltip and its menu (SCR-HOME-02), with the `NotifyIcon` of Windows Forms (ADR-1), which adds itself again when Windows restarts the taskbar (C7) |
| `StopDialog` | asks before the app ends (DLG-HOME-01) |
| `HomeViewModel` | the status, its words, the progress and the command "Update now" for both the window and the icon |
| `Texts` | every visible text, from `Texts.resx`; a test looks for the words that UXR-GEN-001 forbids |
| `SingleInstance` | a named event of the Windows session. A second start sets it and ends; the first then shows its window (C4) |

## Stopping (R-RUN-001.C3)

"Stop BackSync" asks first. Then the run is cancelled and the app waits, for at most 10 seconds, until the unfinished
copy is deleted. When Windows ends the session nothing is asked and the wait is at most 4 seconds, because Windows
allows about 5.

## Threads

The backup runs on a thread of the pool (A-UI-1.K2). Progress returns to the window's thread, once for each whole percent.
