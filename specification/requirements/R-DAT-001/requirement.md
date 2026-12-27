---
id: R-DAT-001
title: What is stored, and where
status: active
version: 0.4.33
rev: 1
page: REQ.DAT
slot: reqs
order: 160
source: [F-RUN-3.C2, F-RST-1.AC4, F-PLC-2.C1]
constrained_by: [A-STORE-1, ADR-6]
design: [SCR-SET-01.E5, SCR-SET-01.E6, SCR-SET-01.S1, DLG-SET-01, DLG-SET-02]
requires: [R-PLC-001]
hash: 42e58ec44382
pins: [specification@0.4.24]
refs: [A-STORE-1, A-UI-1]
---

C1: A-STORE-1 MUST keep its database and logs in the user's local application data folder under `BackSync`.
C2: A-STORE-1 MUST survive a power cut at any moment without losing a completed baseline entry.
C3: A-STORE-1 MUST make a copy of a damaged database, start with an empty one, and tell the user that a first match is needed.
C4: A-STORE-1 MUST write a copy of tasks, places and the settings for new tasks and names to leave out, without file lists, history or sign-ins, to `.backsync-drive` of each drive that holds a backup, within a minute after each change to them or after the drive comes back; as a whole or not at all, never to a drive that is not recognised or is being let go, and a copy that fails MUST NOT end a run.
C5: "Load from a drive" MUST bring in those tasks paused, and ask for each folder that is not found by its own marker; it MUST NOT open an address on the network before the user has chosen "Load".
C6: Tasks brought in from a drive MUST NOT take over any baseline: they begin with a first match, and a backup among them MUST NOT replace or remove files before the user has continued it and answered what its first run asks. Files that were set aside there MUST NOT be deleted before the task has run here.
C7: BackSync MUST NOT send any data over the internet.
C8: A-STORE-1 MUST carry data over from older versions of its database, and MUST refuse a newer one with a message.
C9: Each computer MUST have its own file `settings-<computer id>.json` on the drive, and MUST NOT write over that of another computer or of a newer version.
C10: A copy that is read MUST be checked as a whole before anything is stored; one that is damaged, too large, of a newer version, or whose paths lead elsewhere MUST NOT be loaded, and the user MUST be told which drive it is on.
C11: Loading MUST NOT change a task that has run on this computer. A task from another computer MUST get an identity of its own, the same each time, so that neither computer takes the unfinished checkpoints and set-aside files of the other for its own.
C12: The settings for new tasks and the names to leave out MUST be taken over only when this computer has no tasks; otherwise the user is told which names differ.
C13: The report for someone who helps MUST NOT contain names of files, folders, tasks, computers or drives; the user MUST see it before it is saved, and A-UI-1 MUST NOT send it.
V1: Watching the network during a day of use shows connections to the NAS only.
