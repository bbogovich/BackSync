---
id: DLG-TASK-01
title: Show me first
status: active
version: 0.1.0
rev: 0
maturity: draft
area: TASK
order: 80
kind: dialog
over: [SCR-TASK-01]
serves: [F-RUN-2]
satisfies: [F-RUN-2.AC2]
w: 754
h: 448
hash: c4bab3bba708
pins: [definition@0.4.2, design@0.3.19]
---

E1: Counts | the comparison | "12 files will be copied · 3 replaced · 1 removed"
E2: List | the comparison | what would happen, file, and where; can be filtered by what would happen
E3: Do this now | — | runs the task and closes the dialog
S1: state comparing: → progress and Stop
S2: state nothing to do: → "Both sides already agree"; E3 is hidden
S3: state changed meanwhile: files changed while the dialog was open → the run follows the new state, and the history shows what was done
I1: entry: "Show me first" on SCR-TASK-01
I2: Close changes nothing
A1: each row is read as a sentence, "Copy Holiday.mp4 to Home drive"
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Family photos: what would happen", id: "DLG-TASK-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Nothing has been changed yet").font(.title2).bold()
  Text("12 files will be copied · 3 replaced · 1 removed").id("E1")
  Table(columns: ["What", "File", "Where"], rows: [["Copy", "2026\\Christmas\\IMG_4410.jpg", "to Home drive"], ["Copy", "2026\\Christmas\\IMG_4411.jpg", "to Home drive"], ["Replace", "2026\\Best of.docx", "on Home drive"], ["Remove", "2026\\Blurred.jpg", "from Home drive"]]).frame(width: 672).id("E2")
  Text("Replaced and removed files can be brought back for 30 days.").foregroundStyle(.secondary)
  HStack { Spacer(); Button("Close"); Button("Do this now").buttonStyle(.accent).id("E3") }
}
.padding(24).frame(width: 720)
<!-- file: prose.md -->
Only looks.
