---
id: TC-3
title: What Windows starts
verifies: [C1, C8, C9, C10]
---

Given a made-up list of what Windows starts:

- the first installation writes the quoted path of the installed program with `--tray`; a program in another folder writes nothing
- an entry that the user has switched off in Windows is shown as off, cannot be changed in BackSync, and is the same after a start and after an update
- an entry that was deleted in BackSync is not there after an update
- an entry for a program that is not there leads to a sentence with its path; an entry for another program is named in the settings
- `--tray` opens no window, except when the data of BackSync cannot be used; every other start opens it
