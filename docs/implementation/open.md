# Not built yet, and checks still open

The app is a walking skeleton. The definition, design and specification describe the target; this page says where the
code is behind them.

## Temporary

| Now | Until |
|---|---|
| One fixed task copies `%USERPROFILE%\BackSync\Original` to `%USERPROFILE%\BackSync\Backup`. Both are BackSync's own folders, so that no other file can be replaced. Both are made and marked at the first start | tasks can be set up |
| "Update now" is on the card of Home | the task has its own screen (SCR-TASK-01) |
| After a start the status is "Not checked since BackSync started" (amber), with the time it was last up to date | the status is worked out again (R-HLT-001); then the words of ST-1 apply |
| The fixed task is in the store like any other | tasks can be set up; it can then be removed |
| The attention bar of Home is only a text, about the store | other things need the user (SCR-HOME-01.E1) |
| The app always opens its window when it starts | it starts with Windows (R-RUN-001.C1) |

## Not built yet

- R-RUN-001: C1 (start with Windows), C5 (measured with scheduling) and C6 (battery).
- R-BAK-001: C4 (removals), C7 (the question before the first run into a folder that holds files) and, of C6, the
  modified times of folders. Of TC-1, removals are not tested; of TC-3, only the second part is.
- R-CPY-002: replaced files are set aside, and the code can bring them back, but **no screen lists them or brings them back
  yet** (R-RST-002). Until then they can be copied by hand from the hidden folder `.backsync\removed` of the backup.
- R-CPY-002.C4: the warning when "keep nothing" is chosen, because there is no screen yet where it can be chosen
  (DLG-SETUP-03.E4, SCR-SET-01.E2). The fixed task keeps files for 30 days.
- **Two-way sync is written and tested, but the app cannot start it**: there is no task for it yet (R-SYN-001, R-SYN-003).
  - Questions are only in the result of the run. They are not stored, shown or answered yet (R-SAF-001). Until then, two
    files of the same size in question are read again at each run.
  - The first match (R-SYN-002) and the hold on large changes (R-SAF-002) are missing. Without the hold, a side whose
    files are all gone but whose marker is there has them removed on the other side too, into the set-aside files.
  - The history has no number of removed files yet (M-RUN-1.F7).
  - Files set aside on the source side do not expire yet: `StoredBackup` deletes old ones in the backup only.
  - A folder that holds only left-out files, such as `Thumbs.db`, stays when it is deleted on the other side.
- A backup removes nothing yet (R-BAK-001.C4).
- Reading a copy back from the drive to check it (R-HLT-003). What is compared now is what was read and what was handed to
  the drive.
- R-DAT-001: C4, C5 and C6 (the copy of the settings on drives, and loading it); they follow once drives are known.
  TC-2 is therefore not tested. The questions, the history and the drives have no tables yet.
- The store can keep the state of the last run (the baseline), and the two-way sync plans from it, but
  **a backup only writes it**.
- R-PLC-001: the dialog in which a folder is chosen (DLG-SETUP-02), so nobody can yet choose a folder or see why one is
  refused. An external drive is accepted, but known by its letter until drives are recognised (R-PLC-002).
- **A folder whose marker was deleted stays away**, and the app has no way yet to choose it again.
- Nothing notices that a folder left or came back; it is looked for when "Update now" is clicked.
- Files to leave out: the common patterns always apply. The switch and the list of own names (SCR-SET-01.E3,
  M-TSK-1.F7) are not built, and the scanner does not use a task's own patterns yet.
- The number of online-only files before a task is made (DLG-SETUP-02.S4), and the list of skipped files with the reason
  of each. Home names the first one, and one exact reason only when all are in use or all lack room.
- In a backup, a file that becomes online only between the listing and its copy is still read, and so downloaded.
- Two computers that back up to the same folder at the same time can delete each other's unfinished copies. The file is
  then skipped and copied by a later run.
- The navigation, "Pause everything", "Unplug", notifications, settings and the assistant for a new task.

## Not yet checked on Windows

The code was written and compiled on macOS. The engine and the states of the window have automated tests; the window,
the icon, the dialog, the single instance, the button that makes room, the question for the address behind a drive
letter, the one whether an item is a link and the one for the free room have only been compiled. That Windows refuses to
open a file in use is known from its documentation; the tests ran against the locks of macOS. R-RUN-001.TC-M1, R-DAT-001.TC-M1 (a day of recording the network) and R-SCN-001.TC-M1
have not been run. To check:

1. Closing and minimising the window leave the icon, and a click on it opens the window (C2).
2. "Stop BackSync" asks, and during a large copy leaves no `.backsync-part` file (C3).
3. Signing out during a copy ends the app and leaves no `.backsync-part` file (C3).
4. A second start brings the window of the first to the front (C4).
5. Restarting Explorer brings the icon back (C7).
6. The icon is reached with Windows + B, and Enter opens the window (SCR-HOME-02.A1).
7. After a restart Home shows when the backup was last up to date.
8. With `%LOCALAPPDATA%\BackSync\backsync.db` overwritten by other content, Home shows the attention bar, and the old
   file is kept beside it (R-DAT-001.C3).
9. The tests of the store pass on Windows too, where a file in use cannot be renamed.
10. The power is cut during a backup (R-DAT-001.C2): the automated test ends the process, not the computer.
11. The window and the menu are sharp at 150% and readable in a contrast theme.
12. `.backsync` is hidden in Explorer, on NTFS and on the real NAS. On the Mac every name with a dot counts as hidden,
    so the test there does not show it (R-PLC-001.C2).
13. With `.backsync` deleted from the folder `Backup`, "Update now" copies nothing and shows "Away" with the moon, in
    the window and beside the clock; putting it back makes the backup work again (R-PLC-001.V1).
14. `DriveLetters` names the address behind a letter mapped in Explorer, also when the letter shows as disconnected,
    and names none for a local disk or a letter that another program made without an address (R-PLC-001.C3).
15. A folder on the real NAS is marked, found again, and away when the NAS is off (R-PLC-001.C2, C4).
16. A read-only share is refused as a destination and accepted as an original (R-PLC-001.C5, C6).
17. In OneDrive, a file that is always kept on this device is copied; one that is online only is named as not copied and
    is still online only afterwards (R-SCN-001.C5, C9).
18. A symbolic link, a junction and a disk mounted in a folder are skipped (R-SCN-001.C4).
19. A path longer than 260 characters is copied, also from the NAS, with long paths switched off in Windows
    (R-SCN-001.C6).
20. A folder whose read permission is removed in Explorer is skipped, and its copy stays (R-SCN-001.V1).
21. A document open in Word or Excel is named as open in another program, and is copied by itself within 15 minutes after
    it is closed, at the tries after 1, 5 and 15 minutes (R-CPY-001.C4).
22. While a large file is copied to a slow drive, the original can be saved as soon as it is read (R-CPY-001.C5).
23. With the backup on a nearly full USB drive and on the NAS, "Update now" copies nothing and names the missing amount,
    which agrees with Explorer; the button appears, and set-aside files go only when it is clicked (R-CPY-001.C7, C8,
    R-CPY-002.C5).
24. A replaced file is in `.backsync\removed` with its old contents, on NTFS, on exFAT and on the NAS, also when it was
    read-only (R-CPY-002.C1, C2).
25. A USB drive pulled out during a copy still holds the earlier version, under its real name or among the set-aside
    files, and the next run deletes the leftover (R-CPY-001.C6, V1).
26. On FAT32 and exFAT, a second "Update now" copies nothing (R-CPY-001.C3).
27. With BackSync running for more than a day, set-aside files older than 30 days are deleted (R-CPY-002.C3).
28. A single look at a file (`FolderScanner.Find`) gives the same size, time and attributes as the listing, on NTFS, on
    the NAS and in OneDrive. If not, a two-way sync would skip the file as changed at each run (R-SYN-003.C1).
29. A two-way sync removes a read-only file and a read-only folder, and names a file that is open in another program as in
    use when it compares or removes it (R-SYN-003.C3).
30. A two-way sync between a laptop and the real NAS, ended by pulling the network cable or by sleep, is completed by the
    next run (R-SYN-003.C5).

Points 14 to 16 and 28 to 30 need a small test program, or the dialog in which a folder is chosen.
