---
id: DLG-SETUP-01
title: "Add a task: what do you want to do?"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 20
kind: dialog
over: [SCR-HOME-01]
serves: [F-SET-1]
satisfies: [F-SET-1.AC1]
w: 754
h: 568
hash: 32c8ffc8b6a3
pins: [definition@0.2.0]
---

E1: Keep two folders the same | — | "Work in either folder. Changes and deletions are repeated in the other."
E2: Keep a backup up to date | — | "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days."
E3: Save a checkpoint | — | "A copy of today's files that never changes. Use it to get old versions back later."
E4: Help me choose | — | three short questions that end at one of the choices
S1: state initial: nothing chosen → Next is off
I1: entry: "Add a task" on SCR-HOME-01
I2: Next opens DLG-SETUP-02
A1: the three choices are one group; arrow keys move between them, and the explanation is read with the name
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-01", device: .desktop, chrome: "windows", window: "dialog")

struct Choice: View {
  var icon: String
  var title: String
  var text: String
  var on: Bool = false
  var body: some View {
    HStack(alignment: .top, spacing: 14) {
      Image(systemName: icon).font(.title2)
      VStack(alignment: .leading, spacing: 4) { Text(title).font(.headline); Text(text).foregroundStyle(.secondary) }
      Spacer()
      RadioButton("", checked: on)
    }
    .padding(16).frame(width: 672, alignment: .leading).background(.cardBg).border(on ? "#005fb8" : "#d6d6d6").cornerRadius(6)
  }
}

Wizard(step: "Step 1 of 4", title: "What do you want to do?", back: false) {
  Choice(icon: "arrow.triangle.2.circlepath", title: "Keep two folders the same", text: "Work in either folder. Changes and deletions are repeated in the other.").id("E1")
  Choice(icon: "arrow.right", title: "Keep a backup up to date", text: "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days.", on: true).id("E2")
  Choice(icon: "camera", title: "Save a checkpoint", text: "A copy of today's files that never changes. Use it to get old versions back later.").id("E3")
  HyperlinkButton("Help me choose").id("E4")
}
<!-- file: prose.md -->
The only question whose answer changes what happens to files.
