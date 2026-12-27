# Drives and places

## Use cases

### UC-PLACE-01 Connect a drive { #uc-place-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-PLACE-01](#dlg-place-01), [SCR-PLACE-01](#scr-place-01) | [FL-PLACE-01](#fl-place-01) |

**Serves.** [F-PLC-2](../definition/features/places.md#f-plc-2-recognise-external-drives-whatever-their-letter), [F-PLC-3](../definition/features/places.md#f-plc-3-notice-when-a-drive-or-the-nas-comes-and-goes), [F-BAK-2](../definition/features/backup.md#f-bak-2-back-up-to-more-than-one-drive) · **Satisfies.** F-PLC-2.AC1, F-PLC-3.AC1, F-BAK-2.AC1, F-BAK-2.AC2

The drive letter plays no part.

**Goal.** A drive that was away is brought up to date by plugging it in.

**Preconditions.**

1. The drive was set up before.

**Trigger.** The user plugs the drive in.

**Main success scenario.**

1. BackSync recognises the drive and starts its automatic tasks.
2. SCR-HOME-02 shows that work is going on.
3. A notification says that the drive is up to date.

**Alternatives and exceptions.**

- **1a** the drive is locked with BitLocker → BackSync asks for it to be unlocked in Windows and starts by itself afterwards
- **1b** the drive resembles a known one but is not certain → DLG-PLACE-01 asks what it is
- **1c** the drive has never been seen → nothing happens; it can be added on SCR-PLACE-01

**Outcome.** The drive's date is today's.

### UC-PLACE-02 Unplug a drive safely { #uc-place-02 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](home.md#scr-home-02), [SCR-PLACE-01](#scr-place-01) | [FL-PLACE-03](#fl-place-03) |

**Serves.** [F-PLC-3](../definition/features/places.md#f-plc-3-notice-when-a-drive-or-the-nas-comes-and-goes) · **Satisfies.** F-PLC-3.AC4

Windows' own "Safely remove" works as well: BackSync lets go of the drive when Windows asks.

**Goal.** The drive is taken away without harm.

**Preconditions.**

1. The drive is connected.

**Trigger.** The user chooses "Unplug Home drive" from the icon's menu or on SCR-PLACE-01.

**Main success scenario.**

1. BackSync finishes the file it is copying and stops work on that drive.
2. BackSync asks Windows to release the drive.
3. A notification with the name of the drive says "The drive can be unplugged now."

**Alternatives and exceptions.**

- **2a** another program is using the drive → BackSync says that a program still has files open on it and offers to try again
- **1a** the user pulls the drive out without asking → the unfinished file is discarded and work resumes next time

**Outcome.** The drive is away; the remaining work is remembered.

### UC-PLACE-03 Come home and catch up { #uc-place-03 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-SAFE-01](safety.md#dlg-safe-01) | [FL-PLACE-02](#fl-place-02) |

**Serves.** [F-RUN-3](../definition/features/running.md#f-run-3-catch-up-after-being-away), [F-MIR-1](../definition/features/mirror.md#f-mir-1-keep-two-folders-the-same) · **Satisfies.** F-RUN-3.AC1, F-RUN-3.AC2, F-RUN-3.AC3, F-RUN-3.AC4

The user does nothing but come home.

**Goal.** After a trip, laptop, NAS and drives agree again.

**Preconditions.**

1. Files were changed while the NAS and the drive were away.

**Trigger.** The laptop joins the home network, or the drive is connected.

**Main success scenario.**

1. BackSync finds the NAS and says "Catching up".
2. Folders that are kept the same are compared and brought in step, in both directions.
3. Backups that depend on them run next.
4. SCR-HOME-01 shows each task as up to date.

**Alternatives and exceptions.**

- **2a** a file was changed both on the trip and at home → DLG-SAFE-01 asks; everything else goes on
- **3a** the drive is not connected → its backups wait

**Outcome.** Everything that can be reached agrees; what is still away is named.

## Flows

### FL-PLACE-03 Taking a drive away { #fl-place-03 }

Use case [UC-PLACE-02](#uc-place-02) · screens [SCR-HOME-02](home.md#scr-home-02), [SCR-PLACE-01](#scr-place-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Unplug is chosen"])
  N2["Finish or give up the current file and ask Windows to release the drive"]
  N3{"Did Windows confirm it?"}
  N4(["The drive can be unplugged"]):::done
  N5["Say what still holds the drive"]
  N6(["The user tries again later"]):::done
  N1 --> N2
  N2 --> N3
  N3 -- "yes" --> N4
  N3 -- "no" --> N5
  N5 --> N6
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** The same can be begun on the card of the drive.

### FL-PLACE-01 Is this a drive I know? { #fl-place-01 }

Use case [UC-PLACE-01](#uc-place-01) · screens [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-PLACE-01](#dlg-place-01), [SCR-PLACE-01](#scr-place-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["A drive is connected"])
  N2{"Does it carry a BackSync marker?"}
  N3{"Does the partition serial number match?"}
  N4{"Is a second drive with the same marker connected?"}
  N5{"Do partition and hardware serial numbers match a known drive?"}
  N6["Write the marker again"]
  N7["Ask: the same drive, a copy, or something new?"]
  N8(["Leave it alone"]):::done
  N9(["Start its tasks"]):::done
  N10{"What does the user say?"}
  N1 --> N2
  N2 -- "yes" --> N3
  N2 -- "no" --> N5
  N3 -- "yes" --> N4
  N3 -- "no" --> N7
  N4 -- "no" --> N9
  N4 -- "yes" --> N7
  N5 -- "yes" --> N6
  N5 -- "no" --> N8
  N6 --> N9
  N7 --> N10
  N10 -- "the same drive" --> N9
  N10 -- "leave it alone" --> N8
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** The drive letter and the partition name appear nowhere in this chart.

### FL-PLACE-02 Coming home { #fl-place-02 }

Use case [UC-PLACE-03](#uc-place-03) · screens [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-SAFE-01](safety.md#dlg-safe-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["The NAS can be reached again"])
  N2["Compare laptop and NAS with the last agreed state"]
  N3{"Was a file changed on both sides?"}
  N4["Set that file aside for a question"]
  N5["Exchange all other changes"]
  N6{"Is a backup drive connected?"}
  N7["Update its backups"]
  N8(["Backups wait for the drive"]):::done
  N9(["Everything is up to date"]):::done
  N1 --> N2
  N2 --> N3
  N3 -- "yes" --> N4
  N3 -- "no" --> N5
  N4 --> N5
  N5 --> N6
  N6 -- "yes" --> N7
  N6 -- "no" --> N8
  N7 --> N9
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Folders that are kept the same go first, so that the backup gets the final files.

## Screens

### SCR-PLACE-01 Drives and places { #scr-place-01 }

**Kind:** screen · **Use cases:** [UC-PLACE-01](#uc-place-01), [UC-PLACE-02](#uc-place-02), [UC-HIST-01](history.md#uc-hist-01) · **Status:** draft

**Purpose.**

The partition name and serial number help a person match the card to the label on the drive.

The picture shows the target. As built it is a window of its own, opened with the button "Drives and places" on Home, until the app has its navigation. The button of E3 is alone at the end of the card. E4, E5 and I2 are not built, nor are the parts of E1 that say when the drive was last up to date and that it is late. The states S2 to S11 are described only by their clauses.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-PLACE-01", device: .desktop, chrome: "windows")

Shell(page: "Drives") {
  HStack { Text("Drives and places").font(.title2).bold(); Spacer(); Button("Add a drive", icon: "plus").id("E5") }.frame(width: 742)
  Text("A check reads every file of the backups and checkpoints. Folders that are kept the same are not checked.").foregroundStyle(.secondary).frame(width: 742, alignment: .leading)
  Panel {
    HStack(spacing: 10) { Image(systemName: "local.disk"); Text("Home drive").font(.headline); Spacer(); Status(kind: "ok", text: "Connected · up to date today, 18:31") }
    Text("Partition \"BACKUP_A\" · serial number 5A2C-91F4 · 1.4 TB free of 2 TB").foregroundStyle(.secondary)
    Text("Used by: Family photos, Documents, Family photos monthly")
    HStack(spacing: 8) { Button("Unplug").id("E3"); Button("Check this drive").id("E4"); Text("Last checked 2 October").foregroundStyle(.secondary) }
    Text("41,102 files read, all fine.")
  }
  .id("E1")
  Panel {
    HStack(spacing: 10) { Image(systemName: "local.disk"); Text("Off-site drive").font(.headline); Spacer(); Status(kind: "warn", text: "Away since 3 November · late") }
    Text("Partition \"BACKUP_B\" · serial number 18D0-77AE · kept somewhere else").foregroundStyle(.secondary)
    Text("Used by: Family photos, Documents")
    Text("Last checked 2 May").foregroundStyle(.secondary)
  }
  Panel {
    HStack(spacing: 10) { Image(systemName: "windows.network"); Text("NAS").font(.headline); Spacer(); Status(kind: "ok", text: "Connected") }
    Text("\\\\nas\\family").foregroundStyle(.secondary)
    Text("Used by: Documents, Family photos")
    HStack(spacing: 8) { Button("Check this place"); Text("Never checked").foregroundStyle(.secondary) }
  }
  .id("E2")
}
```

</div>

**States.**

- state away: → grey, "Away since 3 November", with the year when it was another one, and "Away" alone when it was never seen
- state locked: BitLocker → "Away" and "“Home drive” is locked. Unlock it in Windows and BackSync carries on."
- state sign-in needed: the NAS refuses the sign-in → "The NAS “Nas” did not accept the user name or password. Sign in, or ask whoever looks after the NAS.", with a button "Sign in…" that opens the Windows sign-in
- state NAS refused by Windows: unsigned connections → explains that this NAS uses an older kind of connection that Windows blocks, because others could read or change what is sent, and says to look for an update of the NAS and to turn on the newer kind (SMB 3) in its settings
- state unsure: BackSync is not certain whether a connected drive is this one → names it and says so, and that "Update now" asks
- state empty: no drive or NAS is used → "BackSync does not use an external drive or a NAS yet."
- state unreadable: what BackSync knows could not be read → says so, and to close the window and open it again
- state being released: after "Unplug" → "BackSync finishes the current file and lets go of the drive. Wait until it says that the drive can be unplugged."
- state released: Windows has confirmed it → "Can be unplugged", until the drive is connected again
- state in use: Windows did not release the drive → "Another program is using “Home drive”, so do not unplug it yet. Close what is open on it, then click Unplug again."
- state still at work: BackSync itself did not finish in time → "BackSync has not let go of “Home drive” yet, so do not unplug it. Wait a moment, then click Unplug again."
- state checking: after E4 → "Reading: 1,204 of 41,102 files, 12 GB of 310 GB"
- state waiting: a run or restore needs the drive → "Waiting. Something else is using it, and the check goes on after that."
- state check not complete: stopped, or the drive went away → from which day it is, how many files are done, and "Go on"; for a drive that went away or was released also why it ended

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Drive card | one per known drive | friendly name, partition name, serial number, size and free room while it is connected, connected or away since when, and the tasks that use it |
| NAS card | one per network place | friendly name, connected or away since when, its network address, and the tasks that use it |
| Unplug | on the card of a connected drive; disabled while it is being released | finishes the current file and releases the drive; a notification says when it can be unplugged (SCR-HOME-02.E3) |
| Check this drive | on the card of a connected drive or NAS with a backup or checkpoint; "Check this place" on a NAS, "Stop" while it runs, "Go on" after a check that is not complete | reads every backed-up file and compares it; can be stopped and continued; beside it "Last checked 2 October", or from when to when if it took more than a day, or "Never checked"; the date is there also when the drive is away; below it the result as one sentence, and when files are damaged that the history names them (SCR-HIST-01.E4); a sentence above the cards says what a check reads and what it cannot tell |
| Add a drive | connected drives that are not known | opens DLG-PLACE-01 |

**Entry and exit.**

- entry: "Drives and places"
- the cards change by themselves when a drive or the NAS comes or goes
- "Forget this drive…" says which tasks stop and that the files on the drive stay

### DLG-PLACE-01 What is this drive? { #dlg-place-01 }

**Kind:** dialog · **Use cases:** [UC-SETUP-02](setup.md#uc-setup-02), [UC-TASK-02](task.md#uc-task-02), [UC-PLACE-01](#uc-place-01) · **Status:** draft

**Purpose.**

Asked once for each new drive, and again only when something does not add up. One case is not asked about: a sector-by-sector copy
of a drive, connected without its original, carries the same marker and serial number and is taken for it.

The reason in E4 differs by case: the mark agrees but the serial number does not; the serial number agrees but the mark
is missing; it is the same device with another serial number; it carries the mark of a drive that BackSync does not
know; or the known drive is connected too. The mockup shows the
first case, after the first answer was chosen and could not be carried out (E5).

<div class="mock" style="--w:682;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "What is this drive?", id: "DLG-PLACE-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Is this Home drive?").font(.title2).bold()
  Text("That did not work. BackSync could not write to “Home drive”, or a folder on it already belongs to another backup. Check that the drive isn't write-protected, then try again.").bold().frame(width: 600, alignment: .leading).id("E5")
  Text("It carries Home drive's mark, but its serial number is different. This happens after a drive was copied or formatted.").frame(width: 600, alignment: .leading)
  Panel(width: 600) {
    LabeledContent("Partition name", value: "BACKUP_A")
    LabeledContent("Serial number", value: "77B1-0C3E (Home drive had 5A2C-91F4)")
    LabeledContent("Size and format", value: "4 TB, NTFS")
    LabeledContent("Letter today", value: "F:")
  }
  .id("E1")
  VStack(alignment: .leading, spacing: 8) {
    RadioButton("It is Home drive after a repair or a copy", checked: true)
    RadioButton("It is a new drive that replaces Home drive")
    RadioButton("Something else, leave it alone")
  }
  .id("E4")
  TextBox("Name in BackSync", text: "Home drive").frame(width: 600).id("E2")
  CheckBox("This drive is kept somewhere else").id("E3")
  HStack { Spacer(); Button("Cancel"); Button("Continue").buttonStyle(.accent) }
}
.padding(24).frame(width: 648)
```

</div>

**States.**

- state new drive: → E2 and E3 are shown, E4 is hidden
- state unsure: the drive resembles a known one → E4 is shown and says what matches and what does not; nothing is copied until it is answered; E2 and E3 are shown with the first two answers only
- state two alike: two connected drives carry the same marker → asks for one to be unplugged; E2, E3 and E4 are hidden, and the button is "Check again"

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| What Windows says | the drive | partition name, serial number, size, format and present letter |
| Name | the partition name | the name used in BackSync |
| This drive is kept somewhere else | — | sets a longer reminder time |
| Question | why BackSync is unsure | "Home drive after a repair or a copy", "A new drive that replaces Home drive", "Something else, leave it alone"; the first two cannot be chosen while the known drive itself is connected |
| Problem | hidden | says that an answer could not be carried out, and what to check |

**Entry and exit.**

- entry: choosing an unknown drive during setup or with "Add another drive" on SCR-TASK-01, "Add a drive" on SCR-PLACE-01, or an unsure match; while the window is closed or minimised a notification says that there is a question, and the dialog opens when it is clicked or when the window is opened
- "Something else, leave it alone" is the default for S2
- "Check again" → looks at the connected drives again; the dialog returns while the question is still open
- an answer that cannot be carried out → the dialog returns with E5
- "Cancel" → the question stays open; it is asked again after the next run or the next start
