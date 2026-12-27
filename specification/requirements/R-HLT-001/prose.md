**Requirement.** Status comes from dates and results and is worked out anew each time. If the copying stops for any reason at all, the status ages and turns by itself.

**Rationale.** This is the lesson of the NAS. A success that is merely assumed is worse than an honest warning.

A file that is always in use, such as a mail archive, keeps a task from being fully successful. The user can close the program or leave the file out by name.

Nobody is reminded of a checkpoint that is saved only on request. DLG-SETUP-03.S1 asks for no reminder time, so that of a repeating one follows from its period: there is a week to connect the drive, and longer months are not reminded too early.

A checkpoint that keeps failing is tried again each day (R-CHK-002.C5). The user is told beside the clock when it begins to fail, and not again until one has been saved in between; the card keeps saying it, and the reminder of C6 comes in addition once it is late.

A run that hangs looks like work, so it does not hide the age of the last success (C8). A folder on a network may never answer; the clock counts all the same (C9).

**Verification.** Tests of the core, the store and the presentation with a fake clock. That Windows shows the notification has to be looked at.
