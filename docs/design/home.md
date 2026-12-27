# Home and the icon beside the clock

## Use cases

### UC-HOME-01 See whether all is well { #uc-home-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](#scr-home-02), [SCR-HOME-01](#scr-home-01), [SCR-TASK-01](task.md#scr-task-01) | — |

**Serves.** [F-HLT-1](../definition/features/health.md#f-hlt-1-know-that-i-am-protected), [F-RUN-1](../definition/features/running.md#f-run-1-work-quietly-in-the-background) · **Satisfies.** F-HLT-1.AC1, F-HLT-1.AC2, F-HLT-1.AC4, F-RUN-1.AC1, F-RUN-1.AC3

Most days this use case ends at the first step.

**Goal.** Know in a few seconds whether the files are safe.

**Preconditions.**

1. At least one task exists.

**Trigger.** The user looks at the icon beside the clock, or is notified.

**Main success scenario.**

1. SCR-HOME-02 shows the overall status.
2. The user clicks it, and SCR-HOME-01 shows every task and what needs attention.
3. The user opens a task on SCR-TASK-01 to see each side of it.

**Alternatives and exceptions.**

- **2a** a drive is late → the message names it and asks for it to be connected

**Outcome.** The user knows that all is well, or what to do next.

## Screens

### SCR-HOME-02 The icon beside the clock { #scr-home-02 }

**Kind:** tray icon, menu and notification · **Use cases:** [UC-HOME-01](#uc-home-01), [UC-PLACE-01](places.md#uc-place-01), [UC-PLACE-02](places.md#uc-place-02), [UC-PLACE-03](places.md#uc-place-03), [UC-SAFE-01](safety.md#uc-safe-01), [UC-SAFE-02](safety.md#uc-safe-02) · **Status:** draft

**Purpose.** For most days this is all of BackSync that the user sees.

<div class="mock" style="--w:452;--h:477" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Beside the clock", id: "SCR-HOME-02", device: .desktop, chrome: "none")

VStack(alignment: .trailing, spacing: 10) {
  VStack(alignment: .leading, spacing: 6) {
    HStack(spacing: 8) { Image(systemName: "arrow.triangle.2.circlepath"); Text("BackSync").font(.caption); Spacer(); Image(systemName: "xmark").font(.caption) }
    Text("Budget.xlsx has two versions").bold()
    Text("It was changed on the laptop and on the NAS. Choose which one to keep.")
  }
  .padding(14).frame(width: 360, alignment: .leading).background(.cardBg).border(.separator).cornerRadius(8).id("E3")
  VStack(alignment: .leading, spacing: 2) {
    Status(kind: "ask", text: "1 file needs you").padding(8)
    Divider()
    MenuFlyoutItem("Open BackSync")
    MenuFlyoutItem("Update everything now")
    MenuFlyoutItem("Pause everything")
    Divider()
    MenuFlyoutItem("Unplug Home drive")
    Divider()
    MenuFlyoutItem("Stop BackSync")
  }
  .padding(6).frame(width: 260, alignment: .leading).background(.cardBg).border(.separator).cornerRadius(8).id("E2")
  HStack(spacing: 14) {
    Image(systemName: "questionmark.circle").foregroundStyle("#005fb8").id("E1")
    Image(systemName: "wifi")
    Image(systemName: "speaker.wave.2")
    Text("18:42").font(.caption)
  }
  .padding(10).background(.surface).cornerRadius(6)
}
.padding(20)
.frame(width: 420)
```

</div>

**States.**

- state all away: every other place is away → the icon shows the moon and "Waiting for the NAS and Home drive"

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Icon | the most serious status of any task that is not paused (ST-1) | tick, circling arrows, question mark, triangle, cross, moon or, when all are paused, two bars; the tooltip says it in words |
| Menu | — | the status in words, "Open BackSync", "Update everything now", "Pause everything", which reads "Continue" during the pause, one "Unplug …" entry for each connected drive, disabled while that drive is being released, "Stop BackSync" |
| Notification | see UXR-GEN-004 | title, one sentence, and a click opens the question; "Your backup is late" names the original, the backup, the days and the next step, and a click opens SCR-HOME-01; "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01; a large change names the original and how many files would be removed or replaced, with "Nothing was changed yet.", once for each change, and a click opens DLG-SAFE-02; "BackSync is still paused" comes once, a day after "Pause everything", and a click opens SCR-HOME-01 |

**Entry and exit.**

- a click opens SCR-HOME-01; a right click opens the menu
- "Stop BackSync" asks first and says that nothing is copied until it is started again
- "Unplug …" releases the drive like SCR-PLACE-01.E3; when another program uses the drive, SCR-PLACE-01 opens and says so, without a notification

### DLG-HOME-01 Stop BackSync? { #dlg-home-01 }

**Kind:** dialog · **Use cases:** — · **Status:** draft

**Purpose.** Stopping is asked about because nothing is copied afterwards, and nobody would notice. Closing the window is not asked about: BackSync goes on.

<div class="mock" style="--w:494;--h:250" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Stop BackSync?", id: "DLG-HOME-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Stop BackSync?").font(.title2).bold().id("E1")
  Text("Nothing is copied until BackSync is started again. A file that is being copied now is left out and copied next time.").id("E2")
  HStack(spacing: 8) {
    Spacer()
    Button("Stop BackSync").id("E3")
    Button("Keep it running").buttonStyle(.accent).id("E4")
  }
  .frame(width: 412)
}
.padding(24).frame(width: 460)
```

</div>

**States.**

- state asked again: "Stop BackSync" is chosen while the dialog is open → the open dialog comes to the front

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Question | — | "Stop BackSync?" |
| What it means | — | nothing is copied until BackSync is started again; a file that is being copied now is left out and copied next time |
| Stop BackSync | — | discards an unfinished copy, ends the app and removes the icon |
| Keep it running | — | closes the dialog and changes nothing; Escape does the same |

**Entry and exit.**

- entry: "Stop BackSync" in the menu of SCR-HOME-02

### DLG-HOME-02 Something went wrong { #dlg-home-02 }

**Kind:** dialog · **Use cases:** — · **Status:** draft

**Purpose.**

The last resort, so that BackSync never ends without a word (UXR-GEN-003). What is known to go wrong, such as a full drive or a file in use, has its own text on Home and never comes here.

The text of the error can name a file or a folder. It is therefore shown here, to the person whose files they are, and not written to the log.

<div class="mock" style="--w:554;--h:330" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Something went wrong", id: "DLG-HOME-02", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Something went wrong").font(.title2).bold().id("E1")
  Text("BackSync ran into an unexpected error in its window, and goes on running. Look at Home to see whether your backups are up to date. If this happens again, stop BackSync and start it again.").id("E2")
  DisclosureGroup("Technical details") {
    Text("InvalidOperationException 0x80131509: …")
  }
  .id("E3")
  HStack(spacing: 8) {
    Spacer()
    Button("Close this message").buttonStyle(.accent).id("E4")
  }
  .frame(width: 472)
}
.padding(24).frame(width: 520)
```

</div>

**States.**

- state has to stop: BackSync cannot go on → E2 says that nothing is copied until it is started again, and E4 is "Stop BackSync"
- state one at a time: another error arises while the dialog is open → it goes to the log only, unless BackSync has to stop

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Title | — | "Something went wrong", with the icon for a problem |
| Message | — | what happened and what to do: BackSync ran into an unexpected error in its window and goes on running; look at Home to see whether the backups are up to date, and if it happens again, stop BackSync and start it again |
| Technical details | closed | opens to the kind, the number and the text of the error, and where the log is; the text can be copied |
| Close this message | — | closes the dialog; Enter and Escape do the same |

**Entry and exit.**

- entry: an error in BackSync that nothing else explains, also while its window is closed

### SCR-HOME-01 Home { #scr-home-01 }

**Kind:** screen · **Use cases:** [UC-HOME-01](#uc-home-01), [UC-SETUP-01](setup.md#uc-setup-01), [UC-SETUP-02](setup.md#uc-setup-02), [UC-SETUP-03](setup.md#uc-setup-03), [UC-TASK-01](task.md#uc-task-01), [UC-PLACE-01](places.md#uc-place-01), [UC-PLACE-03](places.md#uc-place-03), [UC-SAFE-01](safety.md#uc-safe-01), [UC-SET-01](settings.md#uc-set-01) · **Status:** draft

**Purpose.**

Answers one question: are my files safe?

The picture shows Home on an ordinary day. The states S3 and S5 to S17 and the buttons of I3 to I8 are described only by their clauses.

The navigation pane and the checkpoint card come with later stages. Until then "Add a task", "Drives and places",
"Pause everything" and "Settings" are buttons on Home.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-HOME-01", device: .desktop, chrome: "windows")

Shell(page: "Home") {
  InfoBar("One thing needs you", message: "The Off-site drive was last updated 52 days ago. Connect it to bring it up to date.", severity: .warning).frame(width: 742).id("E1")
  HStack {
    Text("Your folders").font(.title2).bold()
    Spacer()
    Button("Pause everything", icon: "pause").id("E6")
    Button("Add a task", icon: "plus").buttonStyle(.accent).id("E5")
  }
  .frame(width: 742)
  Panel {
    HStack(spacing: 8) {
      Image(systemName: "arrow.triangle.2.circlepath")
      Text("Documents").font(.headline)
      Text("Keep two folders the same").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "The same · checked at 18:38").id("E3")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Documents", kind: "ok", state: "Here")
    PlaceLine(icon: "windows.network", name: "NAS · Documents", kind: "ok", state: "Connected")
    HStack(spacing: 8) { Button("Update now"); Button("Show details") }
  }
  .id("E2")
  Panel {
    HStack(spacing: 8) {
      Image(systemName: "arrow.right")
      Text("Family photos").font(.headline)
      Text("Keep a backup up to date").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "busy", text: "Copying 128 of 412 files")
    }
    ProgressBar(value: 0.31).id("E4")
    PlaceLine(icon: "local.disk", name: "Home drive", kind: "busy", state: "About 6 minutes left")
    PlaceLine(icon: "local.disk", name: "Off-site drive", kind: "warn", state: "Away · last updated 52 days ago")
    HStack(spacing: 8) { Button("Update now"); Button("Show details") }
  }
  Panel {
    HStack(spacing: 8) {
      Image(systemName: "camera")
      Text("Family photos, monthly").font(.headline)
      Text("Save a checkpoint").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "Last one 1 December")
      Button("Save one now")
    }
  }
}
```

</div>

**States.**

- state empty: no task yet → "Nothing is protected yet", the purposes as large buttons (the checkpoint once it can be saved), and a link to the tutorials once there are any
- state all well: nothing needs the user → no attention bar; the title reads "All your folders are up to date"
- state catching up: a place came back → affected cards show "Catching up" during the run that this starts, with the files done of files to do
- state question: a file or a large change waits → the attention bar opens DLG-SAFE-01 or DLG-SAFE-02, the large change first; files read "“Budget.xlsx” is not the same in both places. It stays as it is until you choose." or "3 files are not the same in both places. …", with the button "Choose"
- state paused: everything is paused → a grey bar "Paused. Changes are not being copied."; a task that is paused alone has only its status
- state memory damaged: what BackSync remembers was damaged and started again → the attention bar says so, that no file was touched, where the damaged data is kept, and that the folders must be compared again; it stays until BackSync is stopped
- state memory unusable: a newer BackSync wrote it, or it could not be opened → the attention bar says which, where the data is and what to do; the status is "Problem" and nothing can be started
- state away: a folder is away, seen as soon as it goes or comes back, at the start, every hour, after sleep and when a run is started → the status is "Away" unless a more serious one applies, and a sentence names the folder, says that nothing is copied while it is away and asks to connect it or put it back; for a locked drive, a refused sign-in, a NAS that Windows blocks and a drive that BackSync has let go of to be unplugged the sentence says that instead and what to do
- state no room: the drive has too little room for a run → the status is "Problem", and a sentence says that nothing was copied, on which drive and how much more is needed; when the oldest set-aside files would make up for it, it also says how many and how much, and that deleting them cannot be undone
- state skipped: files were not copied, replaced or removed → the status counts them, and a sentence names the first and what to do; it gives the exact reason when all are open in another program, or all lack room, and otherwise the possible ones; files that are too large for the drive, and names that Windows does not allow, each have a sentence of their own, with the limit of the drive or what is wrong with the name, and what to change; for open files it says that BackSync tries again by itself while it does
- state first match: the backup folder already holds files that differ from the original or that it lacks → the status is "Needs you", and a sentence names the folder, says how many files have to be replaced and how many removed, that nothing has been changed yet, and that these files are kept for 30 days and where; when two folders are kept the same and some files differ, it says that both contain files, with the button "Choose…", which opens the choices of DLG-SETUP-04
- state late: the last success, or the making of the task when there was none, is longer ago than the reminder time → the attention bar names the original, the backup and the days, and says what to do, by whether a folder is away or a run is going on
- state after a restart: the last run was skipped, held, stopped or failed before BackSync was started → the status is as before, and a sentence says what is still known and that "Update now" shows the rest
- state unsure: BackSync is not certain which drive is connected → the status is "Needs you", and a sentence says that "Update now" asks
- state large change: a run is held (F-SAF-2) → the status is "Needs you", and a sentence says how many files are gone or changed and that nothing was changed in the backup; after a restart it says so without the number, until BackSync has looked again
- state not put back: "Put them back" could not restore every file → a sentence says how many, names one, and says what to do
- state saves power: large files wait for the charger (SCR-SET-01.E4) → a sentence names one, says that they are copied by themselves once the computer is plugged in, and that "Update now" copies them at once

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Attention bar | the most serious thing that needs the user | one sentence with what to do; a click opens it; further items are counted, "and 2 more"; what S6 says and each late backup (S12) are all shown, one under the other |
| Task card | one per task | name, purpose in words, one line per folder or drive, a sentence on what happens to changed and deleted files, and "Update now", which runs this task alone and is never the default button; a click, or "Show details", opens SCR-TASK-01; with several destinations each has its own status in its line, and the sentence and the button of S8 to S11 and S13 to S16 are in the line they concern; a button answers for that destination alone |
| Task status | ST-1; with several destinations the most serious of theirs, and of equal ones that with the oldest last success | icon and word; for "Up to date" and "Up to date except …" also when the last check ended, "checked at 18:38" or, when that was not today, with the date; for every other status when the task was last up to date, if it ever was; it is the same after a restart |
| Progress | the running task | files done of files to do, and the time left once it can be estimated; when the status stays more serious than "Copying" during a run (ST-1.V2), they are on a line of their own under it |
| Add a task | — | opens DLG-SETUP-01 |
| Pause everything | — | starts nothing by itself any more until it is clicked again, "Continue", also over a restart; a run in progress is finished, and what the user starts still runs; after 24 hours one notification reminds the user |

**Entry and exit.**

- entry: click on the icon beside the clock, or start BackSync
- "Save one now" on a checkpoint card starts a checkpoint at once
- "Delete 12 files kept there and update", only in S9 with an offer → deletes the files named, then starts the run; nothing is deleted without this click
- "Replace or remove 12 files and update", only in S11 → starts the run with this answer; without the click nothing is changed, and "Update now" asks again
- "Sign in…", only when the NAS refused the sign-in → opens the Windows sign-in, then starts the run
- "Drives and places" → opens SCR-PLACE-01
- "Settings" → opens SCR-SET-01 in the same window, with Back at the top
- "See what changed…", in the attention bar and in the line of the destination, only in S15 once the number is known → opens DLG-SAFE-02 for that destination
