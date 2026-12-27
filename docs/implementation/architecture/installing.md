# Installing, updating and removing

Realizes A-WIN-1 (P6, P7), ADR-9 and the start of A-UI-1; implements R-RUN-004 and R-RUN-001.C1, C8 to C10 (DLG-SET-03,
DLG-SET-04, SCR-SET-01.E1). Nothing here was tried on Windows yet: [points 212 to 239](../open.md#not-yet-checked-on-windows).

There is no separate installer. A published BackSync is a folder with .NET inside, and the `BackSync.exe` in it installs,
updates and removes BackSync for the signed-in user. The reasons, and the tools that were not taken, are in ADR-9.

## Step by step, on the Windows PC

Needed: a clone of the repository on the branch `main`, and the .NET SDK 10 or later from <https://dotnet.microsoft.com/download>.
The SDK is needed only to build; the installed BackSync brings its own .NET. Use an ordinary terminal, **not one opened as
administrator**. All commands are run in the root of the clone.

**Build and test**

1. `dotnet build` ends with 0 warnings and 0 errors.
2. `dotnet test` passes.

**Publish and install**

1. Delete the folder `artifacts\BackSync` if an earlier one is there.
2. `dotnet publish src/BackSync -c Release -r win-x64 --self-contained -o artifacts/BackSync`
   makes the folder: about 270 files, 190 MB. Git ignores `artifacts`.
3. `.\artifacts\BackSync\BackSync.exe --install` opens "Install BackSync". Click **Install**.
4. BackSync's window opens, its icon is beside the clock, and it is in the Start menu.

Without `--install`, `BackSync.exe` just runs from that folder, uses the same data, and does not start with Windows.

**Update**

1. Pull the new code.
2. The number in `<Version>` of `src/BackSync/BackSync.csproj` tells versions apart. If it is the same as the installed one, the
   dialog offers "Install again", which replaces the program all the same.
3. Publish and start it with `--install` as above, and click **Update**. BackSync can be running; it is stopped in an orderly way and
   comes back beside the clock.

**Remove**

1. Open the settings of Windows, **Apps**, **Installed apps**, find BackSync, choose **Uninstall**.
   Or start `& "$env:LOCALAPPDATA\Programs\BackSync\BackSync.exe" --remove` in PowerShell.
2. The dialog says that no backup runs any more. Leave the check box empty to keep settings and history. Click **Remove**.
3. The program's folder goes a moment after the dialog is closed. If it is still there, for example because something was blocked,
   it can be deleted by hand.

### What Windows may say

BackSync is **not signed**: that needs a certificate, which is the user's decision. So expect warnings, and take them as normal
for a program without a known maker:

- **"Windows protected your PC"** (SmartScreen) can appear when the folder was downloaded, or came in a ZIP file that was. "More
  info", then "Run anyway", starts it. Do that only with a folder that you made yourself or whose origin you know.
- A folder that was published on the same PC has no mark of a download, so this message probably does not come. That was not tried.
- **Smart App Control**, on some computers with Windows 11, can block a program that is not signed and offers no exception for a single
  one. BackSync then cannot be installed there. Switching this protection off for BackSync alone is not advised.
- A virus scanner can hold up the first start or the copying.

What is said here about SmartScreen and Smart App Control is general knowledge, not looked up at Microsoft and not tried.

## What was made on the Mac

`dotnet publish` with the command above also works on macOS and gives a Windows program; it was done there on 27 December 2026
with SDK 11.0.100:

| Checked | Result |
|---|---|
| Size | 271 files with the list, 191.6 MB |
| List `BackSync.files.txt` | "BackSync 0.4.0" and 270 files; none missing, none in the folder that is not on it |
| `BackSync.exe` | a Windows program for x64, with a window |
| .NET | the runtime, WPF, Windows Forms and the projection of the Windows SDK |
| SQLite | the native `e_sqlite3.dll` for x64 |
| Texts | inside `BackSync.Presentation.dll`, in English |
| Licences | BackSync's own list inside `BackSync.Presentation.dll`; .NET's in `licences/` |
| Install, install again and remove | done with this folder by the real `Installer`, with stand-ins for Windows: the files were the same byte for byte, and nothing was left over |

Starting it, the registry, the Start menu, the list of apps and the script that deletes the program need Windows. No setup program
or package is made, so nothing has to be *built* on Windows; publishing there only avoids the mark of a download.

## Parts

| Symbol | What it does |
|---|---|
| `AppStarts` (Core) | reads the first word of the command line: `--tray`, `--install`, `--remove`, or none |
| `StartWithWindows` (Core) | the state of the start entry, and what may change it |
| `ProgramList` (Core) | the list `BackSync.files.txt`: the version and every file. It refuses names that lead out of the folder |
| `Installer` (Core) | all decisions and the order of the steps, with `IProgramHost` and `IStartEntry` for Windows |
| `StoreData` (Store) | deletes settings and history: only files that BackSync makes, and the folder when it is empty then |
| `ProgramViewModel`, `Texts.Program.cs` (Presentation) | the states of both dialogs |
| `RunEntry` (Windows) | the `Run` key of the user, and `StartupApproved`, which it only reads |
| `ProgramHost` (Windows) | asks the running BackSync to end, the list of installed apps, the Start menu, the script that deletes the program |
| `SingleInstance` (Windows) | has a second named event, "end", beside the one that shows the window |
| `App.Program.cs`, `ProgramDialog` (app) | show the dialog without opening the database |

`src/BackSync/BackSync.csproj` writes the list and copies the licences of .NET, but only for a self-contained publish. A `bin`
folder has no list, so a developer's build can neither be installed nor set the start entry.
`src/Directory.Build.props` names `win-x64`, so that the lock files are the same for a build and a publish.

## Where things are

| What | Where |
|---|---|
| Program | `%LOCALAPPDATA%\Programs\BackSync`; during an update also `BackSync.new` and `BackSync.old` beside it |
| Settings, history, log | `%LOCALAPPDATA%\BackSync`, never inside the program's folder |
| Start entry | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value `BackSync`: `"…\BackSync.exe" --tray` |
| The user's switch in Windows | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run`, only read |
| List of installed apps | `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\BackSync` |
| Start menu | `%APPDATA%\Microsoft\Windows\Start Menu\Programs\BackSync.lnk` |

## Starting with Windows

The entry itself is the only memory, so the settings show what Windows really does.

| Case | What happens |
|---|---|
| First installation | the entry is written: on |
| Sign-in to Windows, entry on | the icon beside the clock, no window |
| The database is damaged, too new or cannot be opened | the window opens even so, because something needs an answer |
| BackSync already runs | the start by Windows ends silently; a start by the user shows the window of the running one |
| Switched off in BackSync | the entry is deleted. No start and no update writes it again |
| Switched off in the settings of Windows | respected. The settings say so and have a button that opens that page of Windows; BackSync does not switch it on |
| Update or "Install again" | an entry that is there gets the right path if it had another; one that is missing stays missing; the switch of Windows is not touched |
| The entry starts another program or folder | the settings name that path |
| The program of the entry is gone | the settings and a notice on Home say that BackSync does not start any more |
| Run from another folder, such as `bin` | the entry is shown and cannot be changed |
| Removed | the entry is deleted |

If the installed folder is moved, Windows starts nothing, and nobody is told until BackSync is opened. Home says it then.

`StartupApproved` is not documented by Microsoft. An odd first byte is taken as "off"; everything else counts as on.

## An update, in order (R-RUN-004.C2 to C5, C9)

1. What an earlier attempt left is put in order. A `BackSync.old` without a `BackSync` is the program, and gets its name back.
2. All files are copied to `BackSync.new`. The installed BackSync goes on working, and **Cancel** changes nothing.
3. The running BackSync is asked to end, as with "Stop BackSync" but without the question. The dialog waits up to a minute and never ends it by
   force. If it does not end, the copy is deleted and the old version stays.
4. `BackSync` becomes `BackSync.old` and `BackSync.new` becomes `BackSync`. Each rename is tried for 10 seconds, as a virus scanner can hold a file.
5. The list of apps, the Start menu and, if needed, the start entry are written. **If step 4 or 5 fails, the renames and entries are taken back**
   and the old version is started again if it ran.
6. The user's own files in the program's folder are carried over, and `BackSync.old` is deleted.
7. BackSync is started beside the clock if it ran before.

| Going on when the update stops BackSync | What becomes of it |
|---|---|
| A run | the file being copied is given up and its unfinished copy deleted; finished files stay. It goes on after the update |
| A check of a drive | stops; "Go on" continues it where it was |
| Putting files back | stops after the files that are done; the rest has to be started again |

The new version moves the database to its own layout at its first start ([Store](store.md)). An older program never replaces a newer one; one that is run
from another folder says that the data is from a newer version and starts nothing.

If the new version is installed and fails only when it runs, there is no way back built in: `BackSync.old` is gone by then, and the
older version refuses the newer data.

## A removal, in order (R-RUN-004.C6 to C8)

End BackSync, delete the start entry, delete settings and history **if the box was ticked**, take it out of the list of apps and the
Start menu, and delete the files on the program's list once the dialog is closed. A script in the folder for temporary files does the last part, since a running
program cannot delete itself. Files in the program's folder that are not on the list stay, and so does the folder then.

Not looked at, let alone changed: the originals, the backups, checkpoints, files set aside, and `.backsync` and `.backsync-drive` on the drives. With settings kept, a later
installation goes on with the same tasks.
