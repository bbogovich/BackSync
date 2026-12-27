---
id: SCR-SET-01
title: Settings
status: active
version: 0.3.29
rev: 4
maturity: draft
area: SET
order: 150
kind: screen
serves: [F-RUN-1, F-SAF-3, F-PLC-1 (E3)]
satisfies: [F-RUN-1.AC1, F-SAF-3.AC3]
w: 1034
h: 636
hash: b5e88455200c
pins: [definition@0.4.3]
refs: [DLG-SET-01, DLG-SET-02, DLG-SET-03, SCR-HOME-01]
---

E1: Start with Windows | what Windows does for this user | a check box, on to begin with once BackSync is installed (DLG-SET-03), and a sentence under it; switched off, it says that nothing is backed up while BackSync does not run, and that the user then has to start it after each sign-in
E2: Keep removed and replaced files for | — | the value suggested for new tasks, 30 days to begin with; tasks that are there already keep their own; not to keep them warns as in the setup
E3: Files to leave out | — | a check box "Leave out temporary and system files", on to begin with; under it the user's own names, such as "*.iso": what is typed is explained in words before "Add", for example "Every file and folder whose name ends with “.iso”"; a name that would leave out nearly everything, that has a folder in it, that no file can have or that is there already is refused with a sentence; each name can be removed; it says that copies which are there already stay and are no longer updated
E4: Go easy on battery | — | a check box, on to begin with, with the sentence "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once."
E5: Settings from another computer | — | says that a copy is on every backup drive, that whoever has the drive can read the names of folders and drives in it, and that no files, passwords or history are in it; "Load from a drive…" opens DLG-SET-01
E6: About BackSync | — | "Open" shows the version, the licences and the report for someone who helps (DLG-SET-02)
S1: state settings loaded: → the tasks are listed on SCR-HOME-01, paused, and wait until their places are found; the values taken over are shown here
S2: state name removed from E3: → a sentence says that its files are compared with their copies at the next run
S3: state switched off in Windows: the user has switched BackSync off in the settings of Windows → E1 is off and cannot be changed here; a sentence says that only the user can switch it on again, there, with the button "Open the settings of Windows"
S4: state starts something else: Windows is to start another BackSync, or one that is not there any more → E1 is off, and the sentence names the path; the installed BackSync can switch it on, which puts the path right
S5: state not installed: this BackSync runs from a folder in which it was not installed → E1 cannot be changed, and a sentence says why
I1: entry: "Settings" on SCR-HOME-01; Back returns there; changes apply at once, and one that cannot be saved is taken back with a sentence that says so
A1: every switch has a name and a description
