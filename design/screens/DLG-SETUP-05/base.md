---
id: DLG-SETUP-05
title: "Add a task: summary"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 60
kind: dialog
over: [SCR-HOME-01]
serves: [F-SET-1, F-CHK-1 (S1)]
satisfies: [F-SET-1.AC3, F-CHK-1.AC3]
w: 754
h: 466
hash: f30553d386ed
pins: [definition@0.2.0]
---

E1: What BackSync will do | the answers given | two to four full sentences with the friendly names
E2: What happens to deleted files | the purpose | one sentence
E3: What BackSync will never do | the purpose | one sentence that starts with "BackSync will never"
E4: The first run | the comparison or the size | number of files, size, and the time as an estimate once copying has begun
S1: state checkpoint without sharing: → "Each checkpoint on this drive needs the full 212 GB"
I1: entry: Next on DLG-SETUP-03
I2: "Start" creates the task and starts it when it is automatic; the dialog closes and the task appears on SCR-HOME-01
A1: the summary is read as one text
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-05", device: .desktop, chrome: "windows", window: "dialog")

Wizard(step: "Step 4 of 4 · Keep a backup up to date", title: "Is this what you want?", next: "Start") {
  VStack(alignment: .leading, spacing: 8) {
    Text("What BackSync will do").bold()
    Text("Whenever something changes in Family photos on the NAS, BackSync copies it to Home drive and Off-site drive. A drive that is not connected is brought up to date the next time you plug it in.").frame(width: 640, alignment: .leading)
  }
  .id("E1")
  VStack(alignment: .leading, spacing: 8) {
    Text("Files you delete").bold()
    Text("They are removed from the backup too. You can bring them back for 30 days.").frame(width: 640, alignment: .leading)
  }
  .id("E2")
  VStack(alignment: .leading, spacing: 8) {
    Text("What BackSync will never do").bold()
    Text("BackSync will never change or delete anything in Family photos on the NAS.").frame(width: 640, alignment: .leading)
  }
  .id("E3")
  Text("First run: 41,870 files, 212 GB for each drive.").foregroundStyle(.secondary).id("E4")
}
<!-- file: prose.md -->
If the summary sounds wrong, Back leads to the answer that caused it.
