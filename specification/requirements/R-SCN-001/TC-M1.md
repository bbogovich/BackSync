---
id: TC-M1
title: OneDrive, links and long paths on Windows
verifies: [C4, C5, C6, C9]
---

Given a folder in OneDrive with one file that is always kept on this device and one that is online only, when it is backed up, then the first is copied, the second is named as not copied, and it is still online only afterwards.
Given a symbolic link, a junction and a disk mounted in a folder, then all three are listed as skipped and nothing behind them is copied.
Given a file whose path is longer than 260 characters, on the laptop and on a network share, while long paths are switched off in Windows, then it is copied.
