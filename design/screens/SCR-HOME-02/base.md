---
id: SCR-HOME-02
title: The icon beside the clock
status: active
version: 0.1.0
rev: 0
maturity: draft
area: HOME
order: 10
kind: tray icon, menu and notification
serves: [F-RUN-1, F-PLC-3, F-SAF-1 (E3), F-SAF-2 (E3)]
satisfies: [F-RUN-1.AC1, F-RUN-1.AC3, F-PLC-3.AC4]
w: 452
h: 477
hash: 94c61944817a
pins: [definition@0.2.0]
---

E1: Icon | the most serious status of any task (ST-1) | tick, circling arrows, question mark, triangle or moon; the tooltip says it in words
E2: Menu | — | the status in words, "Open BackSync", "Update everything now", "Pause everything", one "Unplug …" entry for each connected drive, "Stop BackSync"
E3: Notification | see UXR-GEN-004 | title, one sentence, and a click opens the question
S1: state all away: every other place is away → the icon shows the moon and "Waiting for the NAS and Home drive"
I1: a click opens SCR-HOME-01; a right click opens the menu
I2: "Stop BackSync" asks first and says that nothing is copied until it is started again
A1: the icon can be reached with Windows + B
<!-- file: mockup.mockitdown -->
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
<!-- file: prose.md -->
For most days this is all of BackSync that the user sees.
