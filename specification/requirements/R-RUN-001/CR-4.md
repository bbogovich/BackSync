---
id: R-RUN-001.CR-4
target: R-RUN-001
kind: revision
version: 0.4.34
date: 2026-12-27
issue: "#31"
summary: "as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows"
from: a6f4b5e8e4f1
to: 7079eecd19fe
---

## Clauses

@ meta.constrained_by
- [A-UI-1, A-RUN-1, ADR-7]
+ [A-UI-1, A-RUN-1, A-WIN-1, ADR-7]
@ meta.design
- [APP-1.W1, APP-1.W2, SCR-HOME-02.E1, SCR-HOME-02.I1, SCR-HOME-02.I2, SCR-SET-01.E1, SCR-SET-01.E4]
+ [APP-1.W1, APP-1.W2, SCR-HOME-02.E1, SCR-HOME-02.I1, SCR-HOME-02.I2, SCR-SET-01.E1, SCR-SET-01.S3, SCR-SET-01.S4, SCR-SET-01.S5, SCR-SET-01.E4, SCR-HOME-01.S19, APP-1.W5]
@ C1 edit
~ {+The installed +}A-UI-1 MUST start with Windows for the current [-user-]{+user, from the first installation on and+} unless this is switched off, without opening its [-window.-]{+window unless its own data is damaged or cannot be used.+}
@ C3 edit
~ A-UI-1 MUST end the app only by "Stop [-BackSync" or-]{+BackSync",+} when Windows ends the [-session,-]{+session or for an update or removal (R-RUN-004),+} and MUST let the current file finish or discard it.
@ C8 insert after C7
+ A-UI-1 MUST show whether Windows really starts it, and MUST NOT change what the user has switched off in the settings of Windows.
@ C9 insert after C8
+ BackSync MUST NOT let a start or an update switch starting with Windows on again.
@ C10 insert after C9
+ A BackSync that is not installed MUST NOT write what Windows starts, and A-UI-1 MUST tell the user when that leads to a program that is not there.

## Files

```diff
--- /dev/null
+++ b/TC-3.md
@@ -0,0 +1,13 @@
+---
+id: TC-3
+title: What Windows starts
+verifies: [C1, C8, C9, C10]
+---
+
+Given a made-up list of what Windows starts:
+
+- the first installation writes the quoted path of the installed program with `--tray`; a program in another folder writes nothing
+- an entry that the user has switched off in Windows is shown as off, cannot be changed in BackSync, and is the same after a start and after an update
+- an entry that was deleted in BackSync is not there after an update
+- an entry for a program that is not there leads to a sentence with its path; an entry for another program is named in the settings
+- `--tray` opens no window, except when the data of BackSync cannot be used; every other start opens it
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,5 @@
 
-**Verification.** Core tests for the battery rule; the rest by hand on Windows, with a measurement.
+The entry that Windows keeps for the user is the only memory of "Start with Windows". So the setting cannot say "on" while nothing starts.
+Windows has a switch of its own for the same thing. Who has used it there finds it respected here, and is shown the way back to it.
+
+**Verification.** Core tests for the battery rule and, with a made-up Windows, for the start; the rest by hand on Windows, with a measurement.
```
