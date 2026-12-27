# Settings

## Use cases

### UC-SET-01 Move to a new computer { #uc-set-01 }

| Screens | Flow |
|---|---|
| [SCR-SET-01](#scr-set-01), [DLG-SET-01](#dlg-set-01), [SCR-HOME-01](home.md#scr-home-01), [SCR-REST-01](restore.md#scr-rest-01) | [FL-SET-01](#fl-set-01) |

**Serves.** [F-RST-1](../definition/features/restore.md#f-rst-1-get-files-back-from-a-checkpoint) · **Satisfies.** F-RST-1.AC4

The tasks start paused on purpose: an empty new laptop must never be taken for a folder whose files were deleted.

**Goal.** The files and the tasks are on a new laptop.

**Preconditions.**

1. A backup drive is connected and BackSync is installed.

**Trigger.** The user opens "Settings" and clicks "Load from a drive…".

**Main success scenario.**

1. On DLG-SET-01 the user picks the copy of the old computer, sees which tasks and folders it brings, and clicks "Load".
2. The tasks appear on SCR-HOME-01, paused; those whose folder does not exist on this computer wait for it.
3. On SCR-REST-01 the user puts the files back, from a checkpoint or from the live backup.
4. The user clicks "Continue" on SCR-HOME-01.

**Alternatives and exceptions.**

- **1a** a folder has another path on this computer → the user picks the new one, at once or later by loading the same copy again
- **4a** the folder is still empty → the first run asks before it removes or replaces anything on the backup
- **1b** the old computer is still in use → the dialog says that its tasks must be stopped first, because both would write to the same backup

**Outcome.** The new laptop has the files and carries on the tasks.

## Screens

### SCR-SET-01 Settings { #scr-set-01 }

**Kind:** screen · **Use cases:** [UC-SET-01](#uc-set-01) · **Status:** draft

**Purpose.**

Few settings, because the choices that matter belong to each task.

The names in E3 hold for all tasks. A name counts for files and folders in every folder, in capital and small letters alike; it is never a path. Leaving something out never deletes it anywhere.

"Start with Windows" (E1) shows what Windows really does, and looks again each time the user comes back to the window. BackSync keeps no note of its own that could differ from it. What the user has switched off in Windows is not switched on by BackSync, because that is the one place where Windows promises the last word to the user.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-SET-01", device: .desktop, chrome: "windows")

Shell(page: "Settings") {
  Text("Settings").font(.title2).bold()
  VStack(alignment: .leading, spacing: 6) {
    SettingsCard("Start with Windows", description: "BackSync starts when you sign in to Windows, with its icon beside the clock and without a window.") { CheckBox("Start with Windows", checked: true) }.id("E1")
    SettingsCard("Keep removed and replaced files for", description: "Used for new tasks. The tasks you have already keep their own number of days.") { ComboBox(items: ["30 days"], selection: "30 days") }.id("E2")
    VStack(alignment: .leading, spacing: 8) {
      Text("Files to leave out").bold()
      CheckBox("Leave out temporary and system files", checked: true)
      Text("Files that Windows, Office and a Mac make for themselves, for example Thumbs.db, files that end with .tmp and files that begin with ~$.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
      HStack(spacing: 8) { TextBox("Name to leave out", text: "*.vhdx").frame(width: 640); Button("Add") }
      Text("Every file and folder whose name ends with “.vhdx”")
      Text("You can leave out more files and folders by their names, in all tasks. Type a name, or a part of it with * for the rest: *.iso means every file that ends with .iso. It counts in every folder, in capital and small letters alike.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
      Text("Copies that are on your drives already stay there as they are, but are no longer updated. Nothing is deleted because it is left out.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
      HStack(spacing: 8) { Text("*.iso").bold(); Text("Every file and folder whose name ends with “.iso”"); Spacer(); Button("Remove") }.frame(width: 742)
    }
    .id("E3")
    SettingsCard("Go easy on battery", description: "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once.") { CheckBox("Go easy on battery", checked: true) }.id("E4")
    SettingsCard("Settings from another computer", description: "A copy of your tasks and settings is on every backup drive that BackSync knows. The names of your folders and drives are in it, so whoever has the drive can read them. No files, no passwords and no history are in it.") { Button("Load from a drive…") }.id("E5")
    SettingsCard("About BackSync", description: "Version, licences, and a report for someone who helps you") { Button("Open") }.id("E6")
  }
  .frame(width: 742)
}
```

</div>

**States.**

- state settings loaded: → the tasks are listed on SCR-HOME-01, paused, and wait until their places are found; the values taken over are shown here
- state name removed from E3: → a sentence says that its files are compared with their copies at the next run
- state switched off in Windows: the user has switched BackSync off in the settings of Windows → E1 is off and cannot be changed here; a sentence says that only the user can switch it on again, there, with the button "Open the settings of Windows"
- state starts something else: Windows is to start another BackSync, or one that is not there any more → E1 is off, and the sentence names the path; the installed BackSync can switch it on, which puts the path right
- state not installed: this BackSync runs from a folder in which it was not installed → E1 cannot be changed, and a sentence says why

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Start with Windows | what Windows does for this user | a check box, on to begin with once BackSync is installed (DLG-SET-03), and a sentence under it; switched off, it says that nothing is backed up while BackSync does not run, and that the user then has to start it after each sign-in |
| Keep removed and replaced files for | — | the value suggested for new tasks, 30 days to begin with; tasks that are there already keep their own; not to keep them warns as in the setup |
| Files to leave out | — | a check box "Leave out temporary and system files", on to begin with; under it the user's own names, such as "*.iso": what is typed is explained in words before "Add", for example "Every file and folder whose name ends with “.iso”"; a name that would leave out nearly everything, that has a folder in it, that no file can have or that is there already is refused with a sentence; each name can be removed; it says that copies which are there already stay and are no longer updated |
| Go easy on battery | — | a check box, on to begin with, with the sentence "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once." |
| Settings from another computer | — | says that a copy is on every backup drive, that whoever has the drive can read the names of folders and drives in it, and that no files, passwords or history are in it; "Load from a drive…" opens DLG-SET-01 |
| About BackSync | — | "Open" shows the version, the licences and the report for someone who helps (DLG-SET-02) |

**Entry and exit.**

- entry: "Settings" on SCR-HOME-01; Back returns there; changes apply at once, and one that cannot be saved is taken back with a sentence that says so

### DLG-SET-01 Load settings from a drive { #dlg-set-01 }

**Kind:** dialog · **Use cases:** [UC-SET-01](#uc-set-01) · **Status:** draft

**Purpose.**

A new computer has other folders and other drive letters. So nothing of the copy is taken for the truth about this one: it says which tasks there were, and the folders are looked for here by their own marks.

The copy lies on a drive that others may have had. It is checked as a whole, and one mistake in it makes it unusable.

<div class="mock" style="--w:1280;--h:800" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "DLG-SET-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Load settings from a drive").font(.title2).bold()
  Text("This brings in the tasks of another computer, or of this one before it was set up anew. Connect one of its backup drives. The tasks arrive paused: nothing is copied or removed until you continue them.").frame(width: 632, alignment: .leading)
  Text("Which settings?").bold()
  RadioButton("OLD-LAPTOP · 19 December 2026, 18:31", checked: true).id("E1")
  Text("On the drive “Home drive”").foregroundStyle(.secondary)
  Text("New here: Family photos, Documents").id("E2")
  VStack(alignment: .leading, spacing: 12) {
    Text("Their folders").bold()
    HStack { VStack(alignment: .leading, spacing: 2) { Text("C:\\Users\\Anna\\Pictures").bold(); Text("For Family photos"); Text("Not found on this computer. Choose where it is now. You can also do that later: the task waits for it.").frame(width: 520, alignment: .leading) }; Spacer(); Button("Choose…") }.frame(width: 632)
    HStack { VStack(alignment: .leading, spacing: 2) { Text("Home drive\\Photos").bold(); Text("For Family photos"); Text("Found: E:\\Photos") }; Spacer(); Button("Choose…") }.frame(width: 632)
    HStack { VStack(alignment: .leading, spacing: 2) { Text("\\\\NAS\\home\\Documents").bold(); Text("For Documents"); Text("On the network. BackSync looks for it after loading, because Windows may sign in there.").frame(width: 520, alignment: .leading) }; Spacer(); Button("Choose…") }.frame(width: 632)
  }
  .id("E3")
  Text("These names are left out here too, as they were there: *.iso").id("E4")
  Text("If the other computer is still in use, stop its tasks before you continue them here. Otherwise both write to the same backup, and each may undo what the other did.").bold().frame(width: 632, alignment: .leading)
  HStack { Spacer(); Button("Look again"); Button("Close"); Button("Load").buttonStyle(.accent).id("E5") }
}
.padding(24).frame(width: 680)
```

</div>

**States.**

- state looking: → a sentence that says what is being looked for
- state no copy: → "There are no settings on the drives that are connected", and what to do
- state unusable copy: a copy is damaged, or a newer BackSync wrote it → a sentence names its drive and the reason; it cannot be chosen
- state folder not found: → it can be chosen now or later; the task waits for it; a folder on the network is looked for only after "Load", because Windows may sign in there
- state folder refused: a chosen folder cannot be used → the reason beside it, and nothing is loaded
- state loaded: → which tasks came in, that they are paused and that their first run asks before it replaces or removes anything; a task that cannot work beside the tasks of this computer is named with the reason
- state other computer: → a warning that its tasks must be stopped there first if it is still in use

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Copies | the connected drives | "Which settings?": the name of each computer, when its copy was written and the drive it is on; the newest first; the one of this computer is called "This computer" |
| Tasks | the chosen copy | the names of the tasks that are new here, and of those that are here already and are left as they are |
| Folders | the chosen copy and this computer | each folder of the new tasks with its address on the other computer, its tasks, and where it was found; "Choose…" shows another one |
| Names to leave out | the chosen copy | taken over when this computer has no tasks yet; otherwise those that differ are named and nothing is changed |
| Load | — | stores the tasks, paused; "Look again" looks for copies anew, "Close" changes nothing |

**Entry and exit.**

- entry: "Load from a drive…" on SCR-SET-01
- loading the same copy again changes no task that has run here; it brings in what is missing, and lets the user show a folder of a task that still waits

### DLG-SET-02 About BackSync { #dlg-set-02 }

**Kind:** dialog · **Use cases:** — · **Status:** draft

**Purpose.** The report says how BackSync is set up and how the last runs went: versions, settings, and for each task its kind, its days, the kind of place of each folder and the numbers of the last run. It has no names of files, folders, tasks, computers or drives, and of the user's own names to leave out only how many there are. So it can be passed on without reading it line by line, and it is shown first all the same.

<div class="mock" style="--w:1280;--h:800" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "DLG-SET-02", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("About BackSync").font(.title2).bold()
  Text("Version 0.4.0").id("E1")
  Text("Licences of the parts that others made").bold()
  Panel(width: 592) {
    Text("Microsoft.Data.Sqlite 10.0.16, Microsoft.Data.Sqlite.Core 10.0.16")
    Text("MIT License. Copyright (c) .NET Foundation and Contributors")
  }
  .id("E2")
  VStack(alignment: .leading, spacing: 10) {
    Text("A report for someone who helps").bold()
    Text("It tells how BackSync is set up and how the last runs went. It has no names of files, folders, tasks, computers or drives. BackSync sends it to nobody: you see it here first, and save it as a file that you can pass on.").frame(width: 592, alignment: .leading)
    Button("Show the report")
    Panel(width: 592) {
      Text("Folders: 4. Drives: 1. Files waiting for an answer: 0.")
      Text("Task 1: Keep a backup up to date. Keeps removed files for 30 days. Paused: no.")
    }
    Button("Save the report…")
  }
  .id("E3")
  HStack { Spacer(); Button("Close") }
}
.padding(24).frame(width: 640)
```

</div>

**States.**

- state report cannot be made or saved: → a sentence says why

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Version | the app | "Version 0.4.0" |
| Licences | the app | every part that others made, with its version and the text of its licence, or for the parts of the Windows SDK where its terms are |
| A report for someone who helps | tasks and last runs | "Show the report" shows the whole text in the dialog; only then "Save the report…" writes it to a file that the user chooses |

**Entry and exit.**

- entry: "Open" beside "About BackSync" on SCR-SET-01
- BackSync sends the report to nobody

### DLG-SET-03 Install or update BackSync { #dlg-set-03 }

**Kind:** dialog · **Use cases:** — · **Status:** draft

**Purpose.** The dialog is BackSync itself, started with another word. There is no setup program. Whoever installs has already seen the warning that Windows gives for programs without a signature, if there is one; the dialog cannot influence that.

<div class="mock" style="--w:1280;--h:800" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "DLG-SET-03", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  VStack(alignment: .leading, spacing: 12) {
    Text("Update BackSync").font(.title2).bold()
    Text("BackSync 0.4.0 is replaced by 0.5.0. Your tasks, settings and history stay.").frame(width: 512, alignment: .leading)
    Text("If BackSync is working, it stops first. This can take up to a minute. What it has not copied by then is copied afterwards; if it is putting files back, start that again.").frame(width: 512, alignment: .leading)
    Text("If something goes wrong, the version you have goes on working.").frame(width: 512, alignment: .leading)
  }
  .id("E1")
  HStack(spacing: 8) { Spacer(); Button("Update").id("E2"); Button("Cancel") }
}
.padding(24).frame(width: 560)
```

</div>

**States.**

- state same version: this version is installed already → the title says so, and "Install again" is offered; the installed program itself only says how to update it
- state newer version installed: → a sentence says that this one could not read its data; there is only "Close"
- state not a whole BackSync: files are missing, or it is the output of a developer's build → a sentence says so and what to do; there is only "Close"
- state copying: → a line says so; "Cancel" stops it, and nothing was changed
- state changing over: the running BackSync is asked to stop → a line says that it is waited for; this cannot be cancelled
- state done: → the title says which version is installed, and a sentence whether it starts with Windows and where to find it
- state not done: → a sentence says that nothing was changed or that everything is as before, why, and what to do; the button can be used again

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| What happens | the folder that BackSync was started from, and what is installed | title "Install BackSync" or "Update BackSync"; for an installation the version, the folder, that no administrator is needed, and that BackSync starts with Windows from now on; for an update both versions, that tasks, settings and history stay, that a BackSync that is working stops first, and that the old version goes on working if something goes wrong |
| Install, Update or Install again | — | does it; "Cancel" has the focus at the beginning |

**Entry and exit.**

- entry: "BackSync.exe --install", started in the folder that was made to be installed
- after an installation BackSync opens its window; after an update only its icon is there again, if it was there before

### DLG-SET-04 Remove BackSync { #dlg-set-04 }

**Kind:** dialog · **Use cases:** — · **Status:** draft

**Purpose.** Removing a backup program is the moment when a user could believe that the backups go with it, or that they still go on. The dialog says both plainly, before and after.

<div class="mock" style="--w:1280;--h:800" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "DLG-SET-04", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  VStack(alignment: .leading, spacing: 12) {
    Text("Remove BackSync?").font(.title2).bold()
    Text("No backup runs any more after this. New and changed files are not copied until you install BackSync again.").frame(width: 512, alignment: .leading)
    Text("Your files, the backups, the checkpoints and the files that were set aside stay where they are. So do the small files by which BackSync knows its backup folders.").frame(width: 512, alignment: .leading)
    Text("If BackSync is working, it stops first. This can take up to a minute.").frame(width: 512, alignment: .leading)
  }
  .id("E1")
  VStack(alignment: .leading, spacing: 2) {
    CheckBox("Also delete the settings and history of BackSync", checked: false)
    Text("Otherwise they stay in “C:\\Users\\Anna\\AppData\\Local\\BackSync”, and BackSync goes on with the same tasks when you install it again. If they are deleted, you have to set the tasks up again.").frame(width: 492, alignment: .leading)
  }
  .id("E2")
  HStack(spacing: 8) { Spacer(); Button("Remove").id("E3"); Button("Cancel") }
}
.padding(24).frame(width: 560)
```

</div>

**States.**

- state done: → "BackSync is removed", that no backup runs any more, whether settings and history are still there and where, and that the program's folder disappears after the dialog is closed
- state settings and history not all deleted: → a sentence names the folder, which the user can delete
- state not done: BackSync did not stop, or Windows did not take the change → a sentence says so and what to do; the button can be used again

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| What happens | — | "Remove BackSync?"; no backup runs any more after this; the user's files, the backups, the checkpoints, the files that were set aside and the small files in the backup folders stay; a BackSync that is working stops first |
| Also delete the settings and history of BackSync | — | a check box, not ticked to begin with; the sentence under it names their folder and says what each choice means for installing BackSync again |
| Remove | — | does it; "Cancel" has the focus at the beginning |

**Entry and exit.**

- entry: "Uninstall" at BackSync in the installed apps of Windows

### FL-SET-01 Moving to a new computer { #fl-set-01 }

Use case [UC-SET-01](#uc-set-01) · screens [SCR-SET-01](#scr-set-01), [DLG-SET-01](#dlg-set-01), [SCR-HOME-01](home.md#scr-home-01), [SCR-REST-01](restore.md#scr-rest-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["BackSync is installed on a new laptop"])
  N2["Load the settings from a backup drive"]
  N3["Put the files back"]
  N4["Continue"]
  N5(["The tasks carry on"]):::done
  N1 --> N2
  N2 --> N3
  N3 --> N4
  N4 --> N5
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** The tasks arrive paused, and wait for folders that are not found. After "Continue" the first run compares the folders anew, and asks before it replaces or removes anything on a backup.
