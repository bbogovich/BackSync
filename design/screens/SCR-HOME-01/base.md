---
id: SCR-HOME-01
title: Home
status: active
version: 0.1.0
rev: 0
maturity: draft
area: HOME
order: 270
kind: screen
serves: [F-HLT-1, F-RUN-1, F-RUN-3, F-SAF-1 (E1 S4)]
satisfies: [F-HLT-1.AC1, F-HLT-1.AC4, F-RUN-3.AC4, F-SAF-1.AC4]
w: 1034
h: 636
hash: 5ece09af7ec2
pins: [definition@0.2.0]
---

E1: Attention bar | the most serious thing that needs the user | one sentence with what to do; a click opens it; further items are counted, "and 2 more"
E2: Task card | one per task | name, purpose in words, and one line per folder or drive; a click opens SCR-TASK-01
E3: Task status | ST-1 | icon, word and the time of the last complete check
E4: Progress | the running task | files done of files to do, and the time left once it can be estimated
E5: Add a task | — | opens DLG-SETUP-01
E6: Pause everything | — | stops automatic work until it is clicked again, "Continue"; after 24 hours a notification reminds the user
S1: state empty: no task yet → "Nothing is protected yet", the three purposes as large buttons, and a link to the tutorials
S2: state all well: nothing needs the user → no attention bar; the title reads "All your folders are up to date"
S3: state catching up: a place came back → affected cards show "Catching up"
S4: state question: a file or a large change waits → the attention bar opens DLG-SAFE-01 or DLG-SAFE-02
S5: state paused: → a grey bar "Paused. Changes are not being copied."
I1: entry: click on the icon beside the clock, or start BackSync
I2: "Save one now" on a checkpoint card starts a checkpoint at once
A1: each card is announced as one sentence: name, purpose, status
<!-- file: mockup.mockitdown -->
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
      Status(kind: "ok", text: "The same · checked 4 minutes ago").id("E3")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Documents", kind: "ok", state: "Here")
    PlaceLine(icon: "windows.network", name: "NAS · Documents", kind: "ok", state: "Connected")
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
<!-- file: prose.md -->
Answers one question: are my files safe?
