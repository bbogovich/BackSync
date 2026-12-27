---
id: TC-1
title: Install and update
verifies: [C1, C2, C3, C5, C8, C9]
---

Given a folder with a whole BackSync:

- it is copied, entered in Windows and started with its window; a folder without its list, or with a file missing, is refused
- a newer one asks the running BackSync to end only after everything is copied, takes its place, and starts it again without a window; one that did not run is not started
- a BackSync that does not end within a minute is left alone, and nothing is changed
- an older one is refused; the same version can be installed again
- a file of the user in the program's folder is still there afterwards
