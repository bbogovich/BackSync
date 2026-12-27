# Home and the icon beside the clock

## Use cases

### UC-HOME-02 Pause or stop BackSync { #uc-home-02 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](#scr-home-01), [SCR-HOME-02](#scr-home-02), [SCR-TASK-01](task.md#scr-task-01), [DLG-HOME-01](#dlg-home-01) | [FL-HOME-02](#fl-home-02) |

**Serves.** [F-RUN-1](../definition/features/running.md#f-run-1-work-quietly-in-the-background), [F-RUN-2](../definition/features/running.md#f-run-2-run-a-task-when-i-say-so) · **Satisfies.** F-RUN-2.AC4, F-RUN-1.AC1

A pause holds back only what starts by itself. Stopping ends the app.

**Goal.** BackSync holds back, for one task or for everything, without forgetting what it has to do.

**Preconditions.**

1. At least one task exists.

**Trigger.** The user wants nothing to be copied for a while.

**Main success scenario.**

1. The user clicks "Pause everything" on SCR-HOME-01 or in the menu of SCR-HOME-02.
2. SCR-HOME-01 says that changes are not being copied, and the icon shows that everything is paused.
3. The user clicks "Continue", and what waited runs by itself again.

**Alternatives and exceptions.**

- **1a** only one task is to wait → on SCR-TASK-01 the user clicks "Pause this task", and later "Continue"
- **2a** a day has passed → one notification reminds the user that everything is still paused
- **1b** BackSync is to end altogether → the user chooses "Stop BackSync" in the menu and confirms on DLG-HOME-01

**Outcome.** A pause stays also after a restart, and a run that the user starts still happens.

### UC-HOME-01 See whether all is well { #uc-home-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](#scr-home-02), [SCR-HOME-01](#scr-home-01), [SCR-TASK-01](task.md#scr-task-01), [DLG-HOME-02](#dlg-home-02) | [FL-HOME-01](#fl-home-01) |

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
- **1a** BackSync ran into an unexpected error → DLG-HOME-02 says what happened and to look at SCR-HOME-01

**Outcome.** The user knows that all is well, or what to do next.

## Screens

### SCR-HOME-02 The icon beside the clock { #scr-home-02 }

**Kind:** tray icon, menu and notification · **Use cases:** [UC-HOME-01](#uc-home-01), [UC-HOME-02](#uc-home-02), [UC-PLACE-01](places.md#uc-place-01), [UC-PLACE-02](places.md#uc-place-02), [UC-PLACE-03](places.md#uc-place-03), [UC-SAFE-01](safety.md#uc-safe-01), [UC-SAFE-02](safety.md#uc-safe-02) · **Status:** draft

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
    Text("“Budget.xlsx” was changed in both places. Choose which one to keep.")
  }
  .padding(14).frame(width: 360, alignment: .leading).background(.cardBg).border(.separator).cornerRadius(8).id("E3")
  VStack(alignment: .leading, spacing: 2) {
    Status(kind: "ask", text: "Needs you · last up to date 27/12/2026 18:20").padding(8)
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

- state all away: every other place is away → the icon shows the moon, and the tooltip and the menu say "Away", with when the task was last up to date

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Icon | the most serious status of any task that is not paused (ST-1) | tick, circling arrows, question mark, triangle, cross, moon or, when all are paused, two bars; the tooltip says it in words |
| Menu | — | the status in words, "Open BackSync", "Update everything now", which saves no checkpoints, "Pause everything", which reads "Continue" during the pause, one "Unplug …" entry for each connected drive, disabled while that drive is being released, "Stop BackSync" |
| Notification | see UXR-GEN-004 | title, one sentence, and a click opens what it is about: a file with two versions or one changed and deleted opens DLG-SAFE-01 at that file; a first run that waits, and several questions of one run told as one, open the window at the first of them; a question about a drive opens DLG-PLACE-01; "Your backup is late" names the original, the backup, the days and the next step, and "Your backup has a problem" names the folder, and both open SCR-HOME-01; a drive or folder that was away has its name as the title, with "It was away, and is up to date again."; "The drive can be unplugged now." has the name of the drive as its title, and a click opens SCR-PLACE-01; a large change names the original and how many files would be removed or replaced, with "Nothing was changed yet.", once for each change, and a click opens DLG-SAFE-02; "BackSync is still paused" comes once, a day after "Pause everything", and a click opens SCR-HOME-01; "Home drive needs a check" comes once, 6 months after the last check of a drive or NAS, also when it is away, and a click opens SCR-PLACE-01 |

**Entry and exit.**

- a left click opens the window (SCR-HOME-01, or the page that was left open); a right click opens the menu
- "Stop BackSync" asks first and says that nothing is copied until it is started again
- "Unplug …" releases the drive like SCR-PLACE-01.E3; when another program uses the drive, SCR-PLACE-01 opens and says so, without a notification

### DLG-HOME-01 Stop BackSync? { #dlg-home-01 }

**Kind:** dialog · **Use cases:** [UC-HOME-02](#uc-home-02) · **Status:** draft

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

**Kind:** dialog · **Use cases:** [UC-HOME-01](#uc-home-01) · **Status:** draft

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

**Kind:** screen · **Use cases:** [UC-HOME-01](#uc-home-01), [UC-HOME-02](#uc-home-02), [UC-SETUP-01](setup.md#uc-setup-01), [UC-SETUP-02](setup.md#uc-setup-02), [UC-SETUP-03](setup.md#uc-setup-03), [UC-TASK-01](task.md#uc-task-01), [UC-TASK-02](task.md#uc-task-02), [UC-PLACE-01](places.md#uc-place-01), [UC-PLACE-03](places.md#uc-place-03), [UC-SAFE-01](safety.md#uc-safe-01), [UC-SAFE-02](safety.md#uc-safe-02), [UC-SET-01](settings.md#uc-set-01) · **Status:** draft

**Purpose.**

Answers one question: are my files safe?

The picture shows Home on an ordinary day, with one backup late. The states S3 and S5 to S17 and the buttons of I3 to I8 are described only by their clauses.

The navigation pane comes with a later stage. Until then "Add a task", "Get files back", "Drives and places",
"Pause everything" and "Settings" are buttons under the cards.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-HOME-01", device: .desktop, chrome: "windows")

VStack(alignment: .leading, spacing: 14) {
  Text("Your folders").font(.title2).bold()
  InfoBar("“C:\\Users\\Anna\\Family photos” was last backed up to “F:\\Family photos” 52 days ago.", message: "The backup folder is away: connect it or put it back, then click Update now.", severity: .warning, isClosable: false).frame(width: 742).id("E1")
  Panel {
    Text("Documents").font(.headline)
    Text("Keep two folders the same")
    Status(kind: "ok", text: "Up to date · checked at 18:38").id("E3")
    LabeledContent("First folder", value: "C:\\Users\\Anna\\Documents")
    LabeledContent("Second folder", value: "\\\\nas\\documents")
    Text("Changes and deletions in one folder are repeated in the other. What is replaced or removed is kept for 30 days in the hidden folder “.backsync\\removed” of its folder.").frame(width: 700, alignment: .leading)
    HStack(spacing: 8) { Button("Update now"); Button("Show details") }
  }
  .id("E2")
  Panel {
    Text("Family photos").font(.headline)
    Text("Keep a backup up to date")
    Status(kind: "warn", text: "Late · last up to date 05/11/2026 18:31")
    ProgressBar(value: 0.31).id("E4")
    Text("Copying, 128 of 412 files done · about 6 minutes left")
    LabeledContent("Original", value: "C:\\Users\\Anna\\Family photos")
    LabeledContent("Backup", value: "E:\\Family photos")
    Status(kind: "busy", text: "Copying, 128 of 412 files done · about 6 minutes left")
    LabeledContent("Backup", value: "F:\\Family photos")
    Status(kind: "warn", text: "Late · last up to date 05/11/2026 18:31")
    Text("Nothing is copied while “F:\\Family photos” is away: it cannot be opened, or what is there now is not the folder BackSync knows. Connect it or put it back, then click Update now.").frame(width: 700, alignment: .leading)
    Text("Files you change or delete in the backup are put back as they are in the original, and files you delete from the original are removed from the backup. What is replaced or removed is kept for 30 days in the hidden folder “.backsync\\removed” of its folder.").frame(width: 700, alignment: .leading)
    HStack(spacing: 8) { Button("Update now"); Button("Show details") }
  }
  Panel {
    Text("Letters").font(.headline)
    Text("Save a checkpoint")
    Status(kind: "ok", text: "Last checkpoint 1 December 2026")
    LabeledContent("Original", value: "C:\\Users\\Anna\\Letters")
    LabeledContent("Checkpoints on", value: "E:\\")
    Text("Each checkpoint is a full copy that is never changed. BackSync never deletes one by itself.").frame(width: 700, alignment: .leading)
    HStack(spacing: 8) { Button("Save one now"); Button("Show details") }
  }
  HStack(spacing: 8) {
    Button("Add a task").id("E5")
    Button("Get files back")
    Button("History")
    Button("Drives and places")
    Button("Pause everything").id("E6")
    Button("Settings")
  }
  .frame(width: 742)
}
.padding(24)
```

</div>

**States.**

- state empty: no task yet → "Nothing is protected yet", the three purposes as large buttons, and a link to the tutorials once there are any
- state all well: nothing needs the user → no attention bar; the title reads "All your folders are up to date"
- state catching up: a place came back → affected cards show "Catching up" during the run that this starts, with the files done of files to do
- state question: a file or a large change waits → the attention bar opens DLG-SAFE-01 or DLG-SAFE-02, the large change first; files read "“Budget.xlsx” is not the same in both places. It stays as it is until you choose." or "3 files are not the same in both places. …", with the button "Choose"
- state paused: everything is paused → a grey bar "Paused. Changes are not being copied." with the button "Continue"; a task that is paused alone has only its status
- state memory damaged: what BackSync remembers was damaged and started again → the attention bar says so, that no file was touched, where the damaged data is kept, and that the folders must be compared again; it stays until BackSync is stopped
- state memory unusable: a newer BackSync wrote it, or it could not be opened → the attention bar says which, where the data is and what to do; the status is "Problem" and nothing can be started
- state away: a folder is away, seen as soon as it goes or comes back, at the start, every hour, after sleep and when a run is started → the status is "Away" unless a more serious one applies, and a sentence names the folder, says that nothing is copied while it is away and asks to connect it or put it back; for a locked drive, a refused sign-in, a NAS that Windows blocks and a drive that BackSync has let go of to be unplugged the sentence says that instead and what to do
- state no room: the drive has too little room for a run → the status is "Problem", and a sentence says that nothing was copied, on which drive and how much more is needed; when the oldest set-aside files would make up for it, it also says how many and how much, and that deleting them cannot be undone
- state skipped: files were not copied, replaced or removed → the status counts them, and a sentence names the first and what to do; it gives the exact reason when all are open in another program, or all lack room, and otherwise the possible ones; files that are too large for the drive, and names that Windows does not allow, each have a sentence of their own, with the limit of the drive or what is wrong with the name, and what to change; for open files it says that BackSync tries again by itself while it does
- state first match: the backup folder already holds files that differ from the original or that it lacks → the status is "Needs you", and a sentence names the folder, says how many files have to be replaced and how many removed, that nothing has been changed yet, and what the task does with these files: kept for its number of days and where, or not kept; when two folders are kept the same and some files differ, it says that both contain files, with the button "Choose…", which opens the choices of DLG-SETUP-04
- state late: the last success, or the making of the task when there was none, is longer ago than the reminder time → the attention bar names the original, the backup and the days, and says what to do, by whether a folder is away or a run is going on; for a repeating checkpoint it says when the last one was saved, and that BackSync saves one by itself once the folder is connected
- state after a restart: the last run was skipped, held, stopped or failed before BackSync was started → the status is as before, and a sentence says what is still known and that "Update now" shows the rest
- state unsure: BackSync is not certain which drive is connected → the status is "Needs you", and a sentence says that "Update now" asks
- state large change: a run is held (F-SAF-2) → the status is "Needs you", and a sentence says how many files are gone or changed and that nothing was changed in the backup; after a restart it says so without the number, until BackSync has looked again
- state not put back: "Put them back" could not restore every file → a sentence says how many, names one, and says what to do
- state saves power: large files wait for the charger (SCR-SET-01.E4) → a sentence names one, says that they are copied by themselves once the computer is plugged in, and that "Update now" copies them at once; a checkpoint with such a file is not started at all, and the sentence says so
- state checkpoint: the card of a checkpoint task → its destinations are headed "Checkpoints on"; the status says when the last one was saved, "Last checkpoint today, 20:15", with "without 2 items" when it lacks files, or "No checkpoint yet"; without enough room (S9) it offers nothing to delete; when checkpoints are repeated and one failed, was cut off or is missing, the sentence says when BackSync tries again by itself and that "Save one now" does it at once, and a failure that repeats is told beside the clock only the first time
- state does not start any more: Windows is to start BackSync from a place where it is not → the attention bar names the place and says what to do: switch "Start with Windows" on again, or install BackSync again; switched off on purpose, nothing is said

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Attention bar | everything that waits for the user | under the title, one sentence for each thing, one under the other: what is wrong with BackSync's own data (S6, S7), a change that could not be saved, that Windows looks for BackSync where it is not any more (S19), each large change that waits, the files with two versions, and each late backup (S12); its button, "See what changed…" or else "Choose" (S4), opens the question; it is hidden when there is nothing to say |
| Task card | one per task | name and purpose in words; the status (E3) with its icon; "Original" and "Backup", or "First folder" and "Second folder", each with its path; a sentence on what happens to changed and deleted files; "Update now", which runs this task alone and is never the default button, and "Show details", which opens SCR-TASK-01 as a click elsewhere on the card does; with several destinations each has its own status in its part, and the sentence and the button of S8 to S11 and S13 to S16 are in the part they concern; a button answers for that destination alone |
| Task status | ST-1; with several destinations the most serious of theirs, and of equal ones that with the oldest last success | icon and word; for "Up to date" and "Up to date except …" also when the last check ended, "checked at 18:38" or, when that was not today, with the date; for every other status when the task was last up to date, if it ever was; it is the same after a restart |
| Progress | the running task | files done of files to do, and the time left once it can be estimated; when the status stays more serious than "Copying" during a run (ST-1.V2), they are on a line of their own under it |
| Add a task | — | opens DLG-SETUP-01 |
| Pause everything | — | starts nothing by itself any more until it is clicked again, "Continue", also over a restart; a run in progress is finished, and what the user starts still runs; after 24 hours one notification reminds the user |

**Entry and exit.**

- entry: click on the icon beside the clock, or start BackSync
- "Save one now" on a checkpoint card, in the place of "Update now", starts a checkpoint at once
- "Delete 12 files kept there and update", only in S9 with an offer → deletes the files named, then starts the run; nothing is deleted without this click
- "Replace or remove 12 files and update", only in S11 → starts the run with this answer; without the click nothing is changed, and "Update now" asks again
- "Sign in…", only when the NAS refused the sign-in → opens the Windows sign-in, then starts the run
- "Drives and places" → opens SCR-PLACE-01
- "Settings" → opens SCR-SET-01 in the same window, with Back at the top
- "See what changed…", in the attention bar and in the line of the destination, only in S15 once the number is known → opens DLG-SAFE-02 for that destination
- "Add a task", "Pause everything" (E5, E6), "Get files back", "History", "Drives and places" and "Settings" → a row of buttons under the cards, in the order Add a task, Get files back, History, Drives and places, Pause everything, Settings; "Get files back" opens SCR-REST-01 and "History" opens SCR-HIST-01, both in the same window, with Back at the top

### FL-HOME-01 Is all well? { #fl-home-01 }

Use case [UC-HOME-01](#uc-home-01) · screens [SCR-HOME-02](#scr-home-02), [SCR-HOME-01](#scr-home-01), [SCR-TASK-01](task.md#scr-task-01), [DLG-HOME-02](#dlg-home-02)

**Flow chart.**

```mermaid
flowchart TD
  N1(["The user looks at the icon, or is notified"])
  N2["Open the window and read the tasks"]
  N3{"Does anything need the user?"}
  N4["Read what it is and do it"]
  N5["Open a task to see each side"]
  N6(["The user knows where things stand"]):::done
  N1 --> N2
  N2 --> N3
  N3 -- "yes" --> N4
  N3 -- "no" --> N6
  N4 --> N5
  N5 --> N6
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Most days the icon is enough.

### FL-HOME-02 Pause, continue or stop { #fl-home-02 }

Use case [UC-HOME-02](#uc-home-02) · screens [SCR-HOME-01](#scr-home-01), [SCR-HOME-02](#scr-home-02), [SCR-TASK-01](task.md#scr-task-01), [DLG-HOME-01](#dlg-home-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Nothing is to be copied for a while"])
  N2{"What is to wait?"}
  N3["Pause everything"]
  N4["Continue"]
  N5["Pause this task, and later continue it"]
  N6[["Confirm stopping"]]:::gate
  N7(["Nothing is copied until BackSync is started again"]):::done
  N8(["Tasks run by themselves again"]):::done
  N1 --> N2
  N2 -- "everything" --> N3
  N2 -- "one task" --> N5
  N2 -- "BackSync is to end" --> N6
  N3 --> N4
  N4 --> N8
  N5 --> N8
  N6 --> N7
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Only stopping is asked about.
