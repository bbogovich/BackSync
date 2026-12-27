---
id: SCR-SET-01.CR-4
target: SCR-SET-01
kind: revision
version: 0.3.29
date: 2026-12-27
issue: "#31"
summary: "as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows"
pins: [definition@0.4.3]
from: 1113880d2adf
to: b5e88455200c
---

## Clauses

@ E1 replace
- Start with Windows | — | on to begin with; switching it off says that backups then depend on starting BackSync
+ Start with Windows | what Windows does for this user | a check box, on to begin with once BackSync is installed (DLG-SET-03), and a sentence under it; switched off, it says that nothing is backed up while BackSync does not run, and that the user then has to start it after each sign-in
@ S3 insert after S2
+ state switched off in Windows: the user has switched BackSync off in the settings of Windows → E1 is off and cannot be changed here; a sentence says that only the user can switch it on again, there, with the button "Open the settings of Windows"
@ S4 insert after S3
+ state starts something else: Windows is to start another BackSync, or one that is not there any more → E1 is off, and the sentence names the path; the installed BackSync can switch it on, which puts the path right
@ S5 insert after S4
+ state not installed: this BackSync runs from a folder in which it was not installed → E1 cannot be changed, and a sentence says why

## Files

```diff
--- a/mockup.mockitdown
+++ b/mockup.mockitdown
@@ -7,3 +7,3 @@
   VStack(alignment: .leading, spacing: 6) {
-    SettingsCard("Start with Windows", description: "Without this, nothing is copied until you start BackSync") { ToggleSwitch(isOn: true) }.id("E1")
+    SettingsCard("Start with Windows", description: "BackSync starts when you sign in to Windows, with its icon beside the clock and without a window.") { CheckBox("Start with Windows", checked: true) }.id("E1")
     SettingsCard("Keep removed and replaced files for", description: "Used for new tasks. The tasks you have already keep their own number of days.") { ComboBox(items: ["30 days"], selection: "30 days") }.id("E2")
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,2 @@
 
-"Start with Windows" (E1) is not built yet: the page has no row for it so far, and the picture shows where it comes.
+"Start with Windows" (E1) shows what Windows really does, and looks again each time the user comes back to the window. BackSync keeps no note of its own that could differ from it. What the user has switched off in Windows is not switched on by BackSync, because that is the one place where Windows promises the last word to the user.
```
