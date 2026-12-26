---
id: DLG-SETUP-02
title: "Add a task: which folders?"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 30
kind: dialog
over: [SCR-HOME-01]
serves: [F-PLC-1, F-BAK-2 (E3), F-SET-1]
satisfies: [F-PLC-1.AC1, F-PLC-1.AC3, F-SET-1.AC2, F-SET-1.AC4]
w: 754
h: 570
hash: bdb2867de2e6
pins: [definition@0.2.0]
---

E1: From | — | "The folder to protect", or "First folder" when two folders are kept the same; "Choose…" offers This laptop, NAS and connected drives by name
E2: To | — | "Where the backup goes", or "Second folder"; for a drive, a folder with the task's name is suggested
E3: Add another drive | — | only for a backup; adds one more place
E4: Room needed | sizes of the folder and the place | "Needs 212 GB · 1.4 TB free"
E5: Name | the folder's name | how the task is called on Home
S1: state does not fit: → "Home drive has 90 GB free and 212 GB are needed"; Next is off
S2: state impossible: one folder is inside the other, or the same place is used by another task as a destination → the reason; Next is off
S3: state large files: the place cannot hold files of 4 GB or more → names the largest file; Next is off
S4: state online-only files: OneDrive keeps files online only → "38 files are not on this laptop and cannot be backed up", with how to change that
I1: entry: Next on DLG-SETUP-01
I2: a drive that is not known yet opens DLG-PLACE-01 first
A1: errors are announced when they appear and are linked to the field
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-02", device: .desktop, chrome: "windows", window: "dialog")

struct Pick: View {
  var icon: String
  var name: String
  var hint: String
  var body: some View {
    HStack(spacing: 12) {
      Image(systemName: icon)
      VStack(alignment: .leading, spacing: 2) { Text(name).bold(); Text(hint).font(.caption).foregroundStyle(.secondary) }
      Spacer()
      Button("Choose…")
    }
    .padding(12).frame(width: 672).background(.cardBg).border(.separator).cornerRadius(6)
  }
}

Wizard(step: "Step 2 of 4 · Keep a backup up to date", title: "Which folders?") {
  Text("The folder to protect").bold()
  Pick(icon: "windows.network", name: "NAS · Family photos", hint: "Only on the NAS, not on this laptop").id("E1")
  Text("Where the backup goes").bold()
  Pick(icon: "local.disk", name: "Home drive · Backups · Family photos", hint: "USB drive, now connected as E:").id("E2")
  HStack {
    Button("Add another drive", icon: "plus").id("E3")
    Spacer()
    Text("Needs 212 GB · 1.4 TB free").foregroundStyle(.secondary).id("E4")
  }
  TextBox("Name", text: "Family photos").frame(width: 672).id("E5")
}
<!-- file: prose.md -->
Paths are shown only as a hint under the friendly name.
