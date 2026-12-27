---
id: SCR-SET-01.CR-2
target: SCR-SET-01
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: 173e8bc2c8d5
to: 583ec4d3f9c6
---

## Clauses

@ E4 edit
~ Go easy on battery | — | {+a check box, +}on to begin [-with:-]{+with,+} [-when-]{+with+} the [-laptop-]{+sentence+} [-runs-]{+"While+} [-on-]{+the+} battery {+is +}below [-20%,-]{+20 %,+} files larger than 100 MB wait until [-it-]{+the computer+} is plugged [-in,-]{+in.+} [-except in a run-]{+Files+} that [-the-]{+you+} [-user-]{+update+} [-started-]{+yourself are copied at once."+}

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -10,3 +10,3 @@
     SettingsCard("Leave out temporary and system files", description: "Files that Windows, Office and a Mac make for themselves") { ToggleSwitch(isOn: true) }.id("E3")
-    SettingsCard("Go easy on battery", description: "Below 20%, large copies wait until the laptop is plugged in") { ToggleSwitch(isOn: true) }.id("E4")
+    SettingsCard("Go easy on battery", description: "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once.") { CheckBox("Go easy on battery", checked: true) }.id("E4")
     SettingsCard("Settings from another computer", description: "A copy of the settings is on every backup drive") { Button("Load from a drive…") }.id("E5")
--- a/prose.md
+++ b/prose.md
@@ -2,2 +2,2 @@
 
-Only the switch for the battery (E4) is built. The others come with the settings of the app.
+Only the check box for the battery (E4) is built: as built the page holds its title, that box and its sentence. The other rows of the picture come with the settings of the app.
```
