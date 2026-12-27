# Not built yet, and checks still open

Most of the app is built, but it has never been run on Windows. The definition, design and specification describe the
target; this page says where the code is behind them, and what still has to be checked. The README on `main` has the short version.

## Temporary

| Now | Until |
|---|---|
| A task in `%USERPROFILE%\BackSync` that an earlier version made by itself is kept as an ordinary task | the user removes it on its page |
| "Drives and places" is a window of its own, opened with a button on Home | the app has its navigation |

## Known defects

- **A sector-by-sector copy of a drive** that is connected without the original is taken for the original (R-PLC-002.C2,
  [Drives](architecture/drives.md#what-a-connected-partition-is)).

## Not built yet

- R-SCN-002 is connected and tested with made-up notices. Its limits:
  - One changed file leads to a scan of both sides, so in a very large folder or on a slow NAS it can take longer than a minute to arrive (F-RUN-1.AC2).
  - A change that keeps a file's size and time is found neither by a notice nor by a scan.
- R-RUN-001: C5 (use of the processor) has not been measured (TC-M1).
- R-RUN-004 [installs, updates and removes](architecture/installing.md) BackSync, with these limits:
  - **It is not signed**, so Windows can warn, or refuse it where Smart App Control is on.
  - BackSync does not look for new versions and does not fetch any.
  - It is a folder with about 270 files, not a single one to download.
  - While a dialog of Windows for choosing a folder is open in BackSync, it may not end in time. The update then says so and changes nothing.
  - There is no way back to the version before once an update is done.
  - A program folder that was moved is noticed only when BackSync is opened.
- R-RUN-002 runs links by itself. Its limits:
  - **A deletion that is spread over many hours is not asked about.** Only what runs remove within an hour is added up (R-SAF-002), so
    just under the limit can go every hour. Each file is still set aside for the days to keep.
  - **What is to be tried again because a file was in use is not stored.** When BackSync is closed before that, also while it waits
    for a place that is away, a task on request copies the file only when the user runs it again. An automatic task finds it at the next start.
- [The page of a task](architecture/app.md#the-page-of-a-task-scr-task-01) lacks these parts:
  - A single destination cannot be taken out of a task, and no design item asks for it.
  - A new destination is not run by itself when the task runs on request: it waits for "Update now".
  - The list of skipped files is known until BackSync ends. After a restart the page has it again after the next run.
  - After a task is removed, the files set aside in its folders stay there, and nothing deletes them when their days are over,
    unless another task uses the folder.
- Large changes are held (R-SAF-002), with these limits: "Put them back" does not bring back files that runs of the last hour had already removed
  (the user finds them under "Recently removed"); and the limits of 20 files and a quarter cannot be set (ADR-8.C1).
- R-CHK-001 saves [checkpoints](architecture/checkpoints.md), with these limits:
  - Whether a finished checkpoint is still undamaged is not checked; its list has the fingerprints for it.
  - After a task is removed, its checkpoints stay on the drive, and BackSync no longer lists them, not even for a new task with the same folder.
  - An unfinished checkpoint of a removed task stays on the drive too. Nothing in File Explorer tells it from a finished one; only the first line of its list does.
- R-RST-001 shows [what changed since a checkpoint](architecture/checkpoints.md#what-changed-since-r-rst-001), with these limits:
  - The 5 seconds of C6 were not measured on Windows.
  - An old version is opened without checking that it is undamaged. A program that is stored in a checkpoint is started by "Open the old version".
- R-CHK-002 repeats [checkpoints](architecture/checkpoints.md#when-they-run), with these limits:
  - **Nothing warns before repeated checkpoints fill the drive.** Each is a full copy and none is deleted by itself. The user learns of it from
    the run that no longer fits.
  - A checkpoint that the user stops is started again an hour later. Only a pause holds it back for longer.
  - Neither Home nor the page of the task says when the next one is due.
- The answer to the first run (R-BAK-001.C9) is not stored, and the files it concerns are only counted, not listed.
- R-HLT-002 has the [history](architecture/history.md), with these limits:
  - It begins with the version that has it. Runs before that are not listed.
  - A drive that leaves and comes back while BackSync is not running is not noted.
  - The page does not follow what happens while it is open.
  - The database keeps its size when entries are deleted. Their room is used again.
- R-RST-002 [puts files back](architecture/restore.md), with these limits:
  - "Undo" is known until the next restore or until BackSync ends. After that the replaced versions are under "Recently removed".
  - Empty folders are not brought back, because the list of a checkpoint has files only.
  - "Look on a drive…" looks three folders deep, and into 2,000 folders at most. Deeper ones are found by choosing their folder.
  - "Recently removed" lists connected places only, and not files of a task that was removed, unless another task uses the folder.
- Two-way sync (R-SYN-001 to R-SYN-003) can be set up. Its limits:
  - The answer to the first match is not stored. When BackSync is stopped before the first run has used it, the next run asks again.
  - The comparison shows how many files there are, not how far it has come.
  - A folder that holds only left-out files, such as `Thumbs.db`, stays when it is deleted on the other side.
- R-RUN-003 [shows what a run would do](architecture/preview.md), with these limits:
  - Files that are open in another program, and new files of the same size on both sides, are known only to the run.
  - A run that goes first makes the look begin again from the start, also after files were read for a first match.
  - The room is looked at for each destination alone, also when two are on one drive.
- R-HLT-003 [checks a drive](architecture/checking.md), with these limits:
  - Windows can answer from its memory for files that were copied or read shortly before. Reading past its cache is not built.
  - A check that was stopped, by the user, an unplugged drive or the end of BackSync, goes on only when the user clicks "Go on".
  - After a file was given up once for a run, it is read to its end, and a run can wait for one large file.
  - Two-way syncs are not checked, nor checkpoints of a task that was removed.
  - "What is wrong" is known until the next check begins; the history has it for 90 days.
- R-DAT-001: the [copy of the settings](architecture/settings.md) on drives, and loading it, are written and tested with real folders on macOS. Their limits:
  - Only drives get a copy. Someone who backs up to the NAS alone has none.
  - Nothing notices that two computers back up into the same folder.
  - Two computers with copied data of BackSync and the same name write the same file.
  - A task that was loaded does not list the checkpoints of the other computer; "Look on a drive…" does.
  - The copy of a computer that is gone, or on a drive that is no destination any more, stays until someone deletes it.
- The store can keep the state of the last run (the baseline), and the two-way sync plans from it, but
  **a backup only counts its files**, to know what a large change is.
- What Windows reports about the developer's real drives has not been seen yet (point 42 below).
- The name of the original on Home stays as it was at the start until BackSync is restarted.
- The hourly look may wake an external drive that sleeps.
- A place stored with a letter that a disk in the computer has taken since is away until it is chosen again.
- **A folder whose marker was deleted stays away**, and the app has no way yet to choose it again.
- R-PLC-003 is written and tested with a made-up Windows. Its limits:
  - A locked drive whose USB case reports no hardware serial number shows "Away", not "Locked".
  - A memory card put into a reader whose letter is always there is noticed by the notice of Windows only.
  - A refusal of the NAS through a mapped letter without an address shows as "Away", without the reason.
- SCR-PLACE-01: "Add a drive" (E5), "Forget this drive…" (I2), and when a drive was
  last up to date. The help page about an older NAS (S4) does
  not exist, so the card has no link.
- R-PLC-004 is written and tested with a made-up Windows. Its limits:
  - While Windows waits for the answer to "Safely remove", the window can stand still for up to 5 seconds.
- **A last success in the future**, after the computer's clock was wrong, delays "Late" until that time has passed.
- Several destinations (R-BAK-002) can be chosen when a backup is set up, and one more added on its page. Their limits:
  - The order of the destinations cannot be changed.
  - A slow drive makes the next one of the same task wait.
- What the refusal of folders that cannot work together (R-SAF-003) cannot tell apart is under
  [Places](architecture/places.md#folders-that-cannot-work-together-r-saf-003).
- The refusal of a drive that cannot hold the largest file (R-CPY-003.C2, C3) has these limits:
  - A destination in a folder where another drive is mounted is judged by the drive with the letter.
  - A rename that changes only upper or lower case, or only the Unicode form, is not carried over (R-BAK-001.C6).
- Files to leave out are the same for all tasks. The names of a single task (M-TSK-1.F7) are stored, but not used and not shown.
- Two computers that back up to the same folder at the same time can delete each other's unfinished copies. The file is
  then skipped and copied by a later run.
- R-UI-002: its notifications, texts and the message about an unexpected error are written. Its limits:
  - A click on a notification about files brings the dialog to the front when it is open already, but does not go to that file.
  - That a problem or a question was told is remembered until BackSync ends; after a restart it can be told again the same
    day.
  - The icons do not grow with the text size of Windows.
- The navigation.

## Not yet checked on Windows

The code was written and compiled on macOS. The engine and the states of the window have automated tests; the window,
the icon, the notification, the refresh after sleep, the dialogs, the text size, the message about an unexpected error, the single instance, the button that makes room or answers the first run, the dialog about a drive, the window of the drives and
places, the notices about devices and the network, the release of a drive with its button, menu entries and notification, the lock of BitLocker, the errors of a real NAS, the sign-in dialog, the list of
external drives with `tools/BackSync.Drives`, the setup dialog and the dialog of the comparison, the page of a task, the settings, the dialogs for loading them and about BackSync, the dialog for installing and removing, the start entry, the list of installed apps, the link in the Start menu, the signal that ends BackSync and the script that deletes the program, "Pause everything" in the menu of the icon, the source of power, the request to stay awake, the runs that start by themselves, the question for the address behind a drive letter, the one whether an item is a link and the one for the free room have only been compiled. That Windows refuses to
open a file in use is known from its documentation; the tests ran against the locks of macOS. R-RUN-001.TC-M1, R-DAT-001.TC-M1 (a day of recording the network), R-DAT-001.TC-M2, R-SCN-001.TC-M1,
R-PLC-002.TC-M1, R-PLC-004.TC-M1, R-RUN-004.TC-M1, R-UI-001.TC-M1 and R-UI-002.TC-M1 have not been run, and neither has a manual check of R-RUN-002; the tutorials of R-UI-001.TC-M1 are not written yet. To check:

1. Closing and minimising the window leave the icon, and a click on it opens the window (C2).
2. "Stop BackSync" asks, and during a large copy leaves no `.backsync-part` file (C3).
3. Signing out during a copy ends the app and leaves no `.backsync-part` file (C3).
4. A second start brings the window of the first to the front (C4).
5. Restarting Explorer brings the icon back (C7).
6. The icon is reached with Windows + B, and Enter opens the window (SCR-HOME-02.A1).
7. After a restart Home shows the same status as before, with the time (R-HLT-001.C1).
8. With `%LOCALAPPDATA%\BackSync\backsync.db` overwritten by other content, Home shows the attention bar, and the old
   file is kept beside it (R-DAT-001.C3).
9. Run `dotnet test` on Windows: every test passes, also those of the store, although Windows refuses to rename a file
    that is in use.
10. Cut the power of the computer during a backup, not just the process. After the restart BackSync opens without the
    notice of damaged data, and Home shows that run as stopped (R-DAT-001.C2).
11. At 150 % and then in a contrast theme, open the window and the menu of the icon: both are sharp and readable.
12. `.backsync` is hidden in Explorer, on NTFS and on the real NAS. On the Mac every name with a dot counts as hidden,
    so the test there does not show it (R-PLC-001.C2).
13. With `.backsync` deleted from the folder of the backup, "Update now" copies nothing and shows "Away" with the moon, in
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
27. Set the date of Windows more than the task's days ahead (30 unless changed) and leave BackSync running for an hour:
    the set-aside files older than that are gone, and younger ones stay (R-CPY-002.C3).
28. A single look at a file (`FolderScanner.Find`) gives the same size, time and attributes as the listing, on NTFS, on
    the NAS and in OneDrive. If not, a two-way sync would skip the file as changed at each run (R-SYN-003.C1).
29. A two-way sync removes a read-only file and a read-only folder, and names a file that is open in another program as in
    use when it compares or removes it (R-SYN-003.C3).
30. A two-way sync between a laptop and the real NAS, ended by pulling the network cable or by sleep, is completed by the
    next run (R-SYN-003.C5).
31. With other files in the folder of the backup before the first run, Home shows "Needs you" with the blue question mark, in the window
    and beside the clock; the numbers are right, nothing has changed, and the button starts the run (R-BAK-001.C7,
    SCR-HOME-01.S11, I4).
32. The button of point 31 is reached and named by the keyboard and Narrator, and Enter elsewhere does not press it.
33. A file deleted from the original leaves the backup with the next run and is in `.backsync\removed`, on NTFS, on exFAT and
    on the NAS, also when it was read-only; one that is open in another program is named and stays (R-BAK-001.C4).
34. Folders in the backup have the original's modified times after a run, on NTFS, on exFAT and on the NAS, and a second
    run changes nothing (R-BAK-001.C6, C13).
35. A file replaced by a folder of the same name, and the reverse, changes places in the backup (R-BAK-001.C11).

36. With a task that runs on request and a reminder of 7 days, set the date of Windows 8 days ahead: within an hour and
    without a click the status is "Late", in the window and beside the clock. 15 days ahead it is "Problem"
    (R-HLT-001.V1).
37. The notification "Your backup is late" appears with both folders, the days and the next step, and is not cut off; a
    click opens the window; it does not come again after a restart on the same day (R-HLT-001.C6, C10).
38. After sleep the status is worked out at once (R-HLT-001.C5).
39. The icons for late, no backup yet, away, problem and paused can be told apart at 100% and 150%, light and dark.
40. While a late backup is updated, the progress is on a line of its own and the status stays "Late" until the end
    (R-HLT-001.C8); the attention bar shows two texts one under the other when the store was also damaged.
41. A database of the version before opens, and Home shows the right last success (R-DAT-001.C8).
42. `dotnet run --project tools/BackSync.Drives`, with each real drive connected in turn and then all together, names every
    drive as "External for BackSync: yes" and the disks in the computer as "no". Note whether each USB case reports a
    hardware serial number, whether two cases report the same one, and whether it stays the same on another port.
43. Two drives set up in BackSync are recognised in both orders and on other ports, also after the marker of one was
    deleted (R-PLC-002.TC-M1), and three exFAT drives in all six orders (R-PLC-002.TC-2).
44. `.backsync-drive` is hidden in Explorer on NTFS and exFAT, and is written without administrator rights.
45. The dialog about a drive shows the right reason and serial numbers, hides the empty lines, can be used with the
    keyboard and Narrator, and "Check again" goes on once one of two copies is unplugged (DLG-PLACE-01).
46. A backup folder stored with a letter by the version before is found on its drive under another letter
    (R-PLC-002.C17).

47. A drive that was set up is noticed within 10 seconds of being connected, and its removal at once, also with the window
    closed and after sleep (R-PLC-003.C1, C2, F-PLC-3.AC1).
48. With the network off, and with the NAS off, the app stays quick and the place is "Away" within about 30 seconds; it is
    back by itself when the NAS is (R-PLC-003.C3, C4).
49. A drive locked by BitLocker shows "Locked", and is connected within 30 seconds of being unlocked (R-PLC-003.C5).
50. A wrong password shows "The NAS did not accept…" and "Sign in…" opens the dialog of Windows. A NAS that offers
    only SMB 1, guest access or no signing shows the other text. Note the error numbers: 384 and 1272 were
    not checked against a source, and 0x80090006 for missing signing is inferred from the documented 0xC000A000
    (R-PLC-003.C6).
51. Pulling the network cable, and a USB drive, during a run stops it, and the next run completes it without a deletion
    (R-PLC-003.V1, C8).
52. An external drive and the disks of the NAS go to sleep while BackSync runs, apart from the hourly look (R-PLC-003.C9).
53. The window "Drives and places" is laid out well with long names and at 150%, can be used with the keyboard and
    Narrator, which reads the serial number digit by digit, and closes with Esc (SCR-PLACE-01).
54. "Unplug" releases a real USB drive without administrator rights, and Windows no longer needs "Safely remove". Try a
    hard disk in a case, a stick and a card reader; the log names the result and the reason of a refusal (R-PLC-004.C2).
55. With nothing open on the drive, click "Unplug": the card says that it can be unplugged. If it says that the drive is in
    use, note the result and the reason from `%LOCALAPPDATA%\BackSync\logs\backsync.log`: BackSync takes any reason other
    than 0 for a refusal.
56. With a file of the drive open in another program, the drive is not released, "Drives and places" opens and says so, and
    "Unplug" works after that program is closed (R-PLC-004.C3).
57. "Safely remove" works at the first try while nothing is copied (R-PLC-004.TC-M1), and also during a run, which leaves no
    `.backsync-part` file. That Windows accepts the handle opened without access rights, and sends the question to
    the hidden window, is not confirmed (R-PLC-004.C4, C6).
58. After a release the drive stays "Can be unplugged" while it is plugged in, and is connected again within 10 seconds of
    being plugged in anew, also when that is done quickly. Note whether Windows still lists the letter, and whether the
    device behind it gets another name (R-PLC-004.C5).
59. With two partitions on one drive, both are released together (R-PLC-004.C7).
60. The menu of the icon lists each connected drive, and disables the entry while the drive is released. The notification
    names the drive, and a click opens "Drives and places" (SCR-HOME-02.E2, E3).
61. The button "Unplug" is named with its drive by Narrator, and the keyboard focus stays in the window when the cards
    change (SCR-PLACE-01.E3).

62. With one backup, the card on Home shows the original, the backup, one status, its sentence and button. With two, each
    destination has its own icon and words, and long names and sentences fit at 150 % (SCR-HOME-01.E2).
63. With two drives that both ask, Narrator names the folder of each button, the keyboard reaches both, and the focus stays
    when a run ends. A change of the status in a line may not be read aloud; only that of the task is announced.
64. Two backups that turn late together give two notifications, the second 10 seconds after the first. The documentation of
    [`NOTIFYICONDATAW`](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/ns-shellapi-notifyicondataw) (read on
    26 December 2026) says that Windows shows one at a time and keeps the next waiting.
65. Two real drives connected in turn for some days each equal the original, and the one that is away shows its last date
    (R-BAK-002.V1, F-BAK-2.AC1).
66. Unplugging the drive that is being updated ends its run, and the other drive is still updated (R-BAK-002.C2).

67. `WindowsDriveRoom.FormatOf` names FAT32, exFAT and NTFS for real drives, also when the folder is not the root. Note
    what it answers for the real NAS, by address and by mapped letter: it is not confirmed that the answer says what
    the NAS can hold (R-CPY-003.C2).
68. A file of 5 GB is refused at setup on a FAT32 stick, which then has no `.backsync`, and is accepted on exFAT. One that
    grows to 5 GB later is named as too large, and its earlier version stays (R-CPY-003.C3, C5, C11).
69. A file named by a Mac with "Ü" on the NAS is copied once, and a second run copies nothing, on NTFS, on exFAT and with
    the NAS as the original (R-CPY-003.C4, V1).
70. What Windows shows for a file on the NAS whose name a Mac wrote with ":" or with a full stop at the end. A NAS may give
    such a name another form, and BackSync then sees that form (R-CPY-003.C1).
71. The sentences on Home about names and sizes fit at 150%, also three one under the other (SCR-HOME-01.S10). This can be
    tried only for a name that Windows lets into the original at all.
72. Run `dotnet run --project tools/BackSync.Drives` with a locked BitLocker drive and others connected: each is listed with
    its serial numbers, and the locked one as locked.

73. A folder on the real NAS is recognised as one when it is chosen by name and by mapped letter (R-SAF-003.C1). By IP
    address it is recognised once it has its marker. Note what Windows names as the address behind each letter.
74. The root of a USB drive, of a mapped letter and of a share is refused, and the suggested folder can be used
    (R-SAF-003.C5). Try a letter that leads to a folder of a share too: it is accepted.
75. A folder reached through a junction, a symbolic link or a letter made with `subst` is recognised by the marker in it or
    above it (R-SAF-003.C1, C2).
76. How long the check takes with a NAS that sleeps or is away: it looks for markers in the folders above and below.

77. Every window and dialog can be used with the keyboard alone, in a sensible order and with a visible focus: Home, "Drives
    and places", the dialog about a drive, "Stop BackSync?" and "Something went wrong" (R-UI-002.C5, TC-M1).
78. Narrator reads a name for every control, the state as a word, and the title of each dialog (R-UI-002.C5).
79. In each contrast theme all texts, icons, borders and the focus can be seen (R-UI-002.C5).
80. With the text size of Windows at 150%, 200% and 225% nothing is cut off, the dialogs scroll, and a change is taken over
    while BackSync runs.
81. A debug build started with `--fail` shows "Something went wrong" and goes on; "Technical details" opens and can be
    copied; the log has the kind, the numbers and the methods, and no text of the error (R-UI-002.C6, C7).
82. An error at the start and one on another thread should show that BackSync has to stop, and it should end after the button
    is clicked. Nothing in the app can cause these, and no test does: check it if one happens, or with a debug build changed
    to throw there.
83. A click on a notification opens Home, "Drives and places" or the dialog about the drive, also when the window was closed
    or minimised (R-UI-002.C4), and a click on an older one in the notification centre does no harm.
84. The notifications for a problem, for a backup that caught up and for the first run that waits appear once, and are not
    cut off (R-UI-002.C3).
85. A first match between a laptop and the real NAS, and one with an exFAT drive, counts files that were copied by hand
    earlier as the same without reading them, in summer time and in winter time (R-SYN-002.C3).
86. With "both", the copy under its new name is made beside the file on the NAS and on exFAT, also in a long path and with
    a place name that holds characters Windows refuses (R-SYN-002.C7).
87. A first match that is ended by pulling the cable or by sleep is completed by the next one, and every version is still
    there (R-SYN-002.C13, V1).

88. The dialog about a large change opens from the button in the attention bar, from the one in the line, and with a click on
    the notification, also when the window was closed or minimised (DLG-SAFE-02.I1). Empty the original by hand, but keep
    its `.backsync` folder, then click "Update now": the backup keeps every file.
89. In that dialog the focus is on "Leave everything as it is"; Enter, Esc and closing the window change nothing
    (DLG-SAFE-02.E5, A1). Narrator reads the title, the numbers and the table with its headers.
90. The dialog fits, and scrolls, with a long path, with "Show all" for more than 100 folders, and with the text size of
    Windows at 225%.
91. "Put them back" returns the files to the original on NTFS, with their times, and those present before are in the hidden folder
    of the original. With one of them open in another program, Home names it, and the next run is held for it (R-SAF-002.C13).
92. The question goes away by itself, within an hour, when the files are copied back by hand (R-SAF-002.C8), and is still
    there after BackSync or Windows was restarted (C9).
93. A drive that was away while the original was emptied is held when it is back, and the answer given for another drive does
    not count for it (R-SAF-002.C10).
94. "Put them back" that is ended by pulling the cable or by sleep leaves no half file, and the next run is held for the
    rest (R-SAF-002.C13).

95. The dialog about files with two versions opens from the attention bar and with a click on the notification, also when the
    window was closed or minimised, at the file of the notification (DLG-SAFE-01.I1, R-UI-002.C4).
96. In that dialog the focus is on the title at the start and after each answer, Enter answers nothing, and Esc and closing decide
    nothing (E6, A1). Tab reaches every button, and the focus stays where it is while the dialog looks again every 5 seconds.
    Narrator tells the two "Keep this one" and "Open" buttons apart by their place and reads "This version has just changed.".
97. Both versions look alike, also in high contrast, and the dialog fits or scrolls with long names and with the text size of
    Windows at 225%. Texts that are not needed leave no gap.
98. "Open" shows the read-only copy in the program for it, for a file on NTFS, on exFAT and on the NAS; the copy is gone after the
    next start of BackSync (I2). A file without a program for it gives a sentence, not an error.
99. A file that is saved in Office or on the NAS while the dialog is open is marked as changed, and the earlier answer is not
    taken (S2). With the NAS switched off the dialog stays usable and says so (S3).
100. Each answer is carried out by a two-way sync with the real NAS and with an exFAT drive, and the version that was not chosen
    is in `.backsync\removed` (R-SAF-001.C4).

**Setting up a task (R-UI-001)**

101. All steps of the setup can be used with the keyboard alone and with Narrator: the focus is on the title after each step, the
     choices are read with their explanations, and an error is read when it appears.
102. The dialog fits or scrolls at 150% and with the text size of Windows at 225%; Back, Next and Cancel stay visible.
103. Enter in the box of a folder takes the path and does not go to the next step. `\\nas\documents` on the real NAS is accepted, and in
     the next task the NAS is offered by name (C7). A NAS that asks for a sign-in is refused with a reason that helps.
104. "Choose…" opens the folder picker at the place that was picked, also for a NAS and a drive.
105. A new drive shows "Name this drive…"; after naming, Next can be clicked. With "This drive is kept somewhere else" the reminder starts at 45 days.
106. Cancel at each step, and a "Start" that is refused, leave no `.backsync` in either folder (C6).
107. "Stop" ends the comparison of two large folders at once, and a date opens that version of the file, from the NAS too.
108. After BackSync was stopped before the first match had run, "Choose…" on Home asks again and the answer is carried out.
109. With two tasks, each card has its own status, progress and buttons, and "Update everything now" in the menu of the icon
    runs one after the other, "Keep the same" first.
110. A large change in a two-way task opens the dialog, and "Put them back" and "Go ahead" work for both directions (R-SAF-002).
111. The task that an earlier version made by itself is still there, with its folders and its last success.
112. Without a task Home shows the two large buttons; each opens the setup with its purpose chosen.

**Finding changes (R-SCN-002)**

113. A file that is saved in Word, one that is copied in with Explorer and a folder that is moved in each lead to one run, and that run to no other.
114. A two-way task between the computer and the NAS notices a file that another computer saves on the NAS, or the scan after 15 minutes finds it.
115. Copying many thousands of small files in at once overflows the buffer: the log says so, and every file arrives.
116. With an automatic two-way task on a USB drive and nothing being copied, "Safely remove" works at the first try (R-PLC-004.TC-M1), and so does "Unplug".
     After connecting it again a change on it is noticed.
117. Pulling the drive out, and switching the NAS off, end the watch without an error on the screen, and the next arrival leads to one full scan.
118. After sleep each automatic task runs once, and changes are noticed again.
119. A watched folder can still be renamed and deleted in Explorer, or it is known what Windows says.

**Runs by themselves and the pause (R-RUN-002, R-RUN-001.C5, C6)**

120. A drive that is connected, and a NAS that is switched on, lead to a run within 10 seconds after they are noticed. With both kinds of task due, "Keep the same" runs before the backup.
121. While a run is held for a large change, or waits for the answer to the first run, no run changes the files, and the notification does not come again the same day.
122. "Pause everything" in the menu of the icon turns the icon grey with its bar, still holds after a restart, and becomes "Continue". "Update now" works meanwhile. After 24 hours one notification reminds of it.
123. "Unplug" during an automatic run ends it, and no run takes the drive again.
124. In a terminal run as administrator, `powercfg /requests` lists BackSync during a run on mains power and not afterwards.
    Two values that BackSync hands to Windows for this are unconfirmed: `PowerRequestSystemRequired` = 1 and
    `POWER_REQUEST_CONTEXT_VERSION` = 0.
125. On battery below 20 % an automatic run leaves out a file of more than 100 MB, and copies it after the charger is connected. It is unconfirmed that Windows reports the charge passing 20 % (`PowerModeChanged`, `StatusChange`).
126. A computer with Modern Standby that goes to sleep on battery during a run goes on correctly after it wakes up.
127. While nothing changes, BackSync uses less than 1 % of the processor (R-RUN-001.TC-M1).

**The page of a task and the settings (SCR-TASK-01, SCR-SET-01.E4)**

128. A click on a card and "Show details" open the page, "Back" leads to Home, and the focus lands where one expects it each time.
129. The tables scroll with the wheel and are readable at 150% and with the largest text size, and Narrator reads each row as one sentence.
130. Changing the name, the times and the days to keep, adding a drive and pausing one task work with the mouse and with the keyboard.
131. Removing a task takes the card away, and every file on both sides is still there.
132. The switch for the battery is still as it was set after a restart.

**The look**

133. Compare Home, the menu of the icon, the page of a task, the settings, the steps of the setup and the dialog about a drive
     with their mockups in the design site: the same parts in the same order with the same words. Note each difference.

**Checkpoints (R-CHK-001, SCR-TASK-01.E6)**

134. A checkpoint task made in the setup saves its first checkpoint at once, and "Save one now" on the card and on the page another. The folder in File Explorer has every file, and each is marked read-only.
135. On an exFAT drive and on the NAS: saving, listing and deleting work, also where the drive keeps no read-only mark.
136. Pulling the drive out during a checkpoint: it is not in the list. After the drive is connected again, its folder is gone without a click, and the earlier checkpoints are unchanged.
137. "Open" shows the folder of the checkpoint in File Explorer. "Delete…" takes the focus to the question, also when it is clicked for a second checkpoint while the first question is open; "Keep the checkpoint" deletes nothing.
138. A drive that becomes full during a checkpoint is reported as full, on NTFS, exFAT and the NAS (`ERROR_DISK_FULL`, `ERROR_HANDLE_DISK_FULL`), and the new checkpoint is gone.
139. The three large buttons of the empty Home, which now share a style, look and read as before; Narrator reads each name and explanation.
140. The table of checkpoints is readable at 150%, its two buttons can be reached with the keyboard, and Narrator names the date of each. The forms "Change" and the step "When should it run?" show no reminder and no days to keep for a checkpoint, and show both for other tasks.

**Repeated checkpoints (R-CHK-002)**

141. The step "When should it run?" offers "Only when I ask", "Every week", "Every month" and "Every 3 months" for a checkpoint, with the first one set. The keyboard reaches each, and Narrator reads its explanation. "Change" on the page shows the same four, with the present one set.
142. After the clock of Windows is set a month ahead, a task with "Every month" saves one checkpoint without a click, within an hour or after a restart. Three months ahead it saves one as well, not three.
143. The same with the drive disconnected: nothing starts and no error appears. When the drive is connected, one checkpoint starts by itself.
144. Pulling the drive out during such a run and connecting it again: the unfinished folder goes away, and the next try comes an hour later, not at once.
145. With too little room on the drive: one notification, a red card, and no second notification from the try on the next day.
146. On a laptop below 20 % and on battery, with a file of more than 100 MB in the folder: nothing is written, the card says why, and the checkpoint starts when the charger is connected.
147. "Pause everything" and the pause of the task hold a checkpoint that is due, and "Continue" starts it.

**What changed since a checkpoint (R-RST-001, SCR-REST-01)**

148. "Get files back" on Home, and on a checkpoint of the page of a task, open the page; the second with that checkpoint chosen. "Back" returns.
149. After one file is deleted, one edited and one only copied anew: one under "Deleted", one under "Changed", and the third is unchanged.
150. A checkpoint of 50,000 files on an internal disk shows its first results within 5 seconds (C6). The list scrolls smoothly, by wheel and keyboard, and typing in the search does not hang.
151. "Open the old version" of a document in Word: it opens read-only, saving asks for another name, and the folder of the checkpoint is unchanged, with no temporary file in it.
152. A folder without permission, a file that is only online (OneDrive) and a link: each is "Not known" with its reason, and none is under "Deleted". Nothing is downloaded.
153. "Unplug" for the drive of the original during a comparison: the drive is released, the page says that comparing was stopped, and no file is called deleted. The same when the drive is pulled out, and with the NAS switched off.
154. The original on an exFAT drive, and after the change to or from daylight saving time: files that were not touched are unchanged.
155. The page is readable at 150% and with the largest text size; the keyboard reaches everything, and Narrator reads each row as one sentence and tells of the result.
156. The table of skipped files and the one of checkpoints on the page of a task still show every column with wrapped texts, scroll, and hand the wheel on as before; their columns are now made in code (`TextColumn`).

**Putting files back (R-RST-002, SCR-REST-01)**

157. Tick two files, by mouse and by space bar, and put them back: they are in the old folder, not read-only, and the replaced version is under "Recently removed". "Undo" makes the folder as it was.
158. A replaced document that is open in Word is left as it is and listed with the reason; the other files are put back.
159. A file in the checkpoint that was altered by hand (after its read-only mark was cleared) is named as damaged, and the present file is unchanged.
160. "Put them in another folder…" opens the dialog of Windows for folders; a name that is taken gets a number.
161. On a second computer without tasks: "Look on a drive…" finds a checkpoint and a live backup, opens an old version and puts files into a folder. The drive has no new file afterwards, checked with a list made before.
162. "Recently removed" lists files of an internal disk, an external drive and the NAS, the newest first, with the days left; a file set aside by a backup comes back to the original folder.
163. A file put back into a folder of a two-way sync appears on the other side and is not removed again; the same with a backup, on NTFS, exFAT and the NAS.
164. More than 20 files, and more than a quarter of the folder, replaced by a restore: the page names the task that will ask; the dialog asks, and carrying on keeps the restored files.
165. Pulling out the drive of the checkpoint, and that of the folder, and "Unplug" and "Stop" during a restore: each file is the old or the new one, no part file stays after the next run, and the page says what was done.
166. A disk with too little room: nothing is begun, and the page says how much is missing.
167. Quitting BackSync, and signing out of Windows, during a restore of a large file: the present file is whole.
168. The page is readable at 150% and with the largest text size; the keyboard reaches both lists, all ticks and buttons, and Narrator tells the number of ticked files, the progress and the result.
169. Files and paths with reserved names (`CON`), with more than 260 characters, and two that differ only in case are put back or named with the reason.

**What happened (R-HLT-002, SCR-HIST-01)**

170. "History" on Home opens the page in the window, and "Back" returns. The first start with this version keeps the tasks, their status and their questions.
171. A file is copied, changed on both sides, answered and deleted: the search for a part of its name, in capitals, shows the four sentences, the latest first.
172. An external drive is pulled out and put back, and the NAS is switched off and on: each is told once, with how long it was away. "Unplug" followed by pulling out is told as well.
173. After ending BackSync in Task Manager during a run of many files, the run is listed as one that did not come to its end, with exactly the files that are on the drive.
174. A first run of 100,000 files or more to an external drive is not noticeably slower than with the version before; its entry opens at once and its list scrolls smoothly, by wheel and keyboard.
175. "Only problems" and the choice of a task change the list; a task that was removed can still be chosen; a renamed drive has its old name in old entries.
176. "Save as a file…" opens the dialog of Windows; the file has only the rows that are listed, and Notepad shows its quotation marks and dates correctly. A folder without permission is told.
177. Times and dates are those of the Windows clock, also after the time zone was changed.
178. The page is readable at 150% and with the largest text size; the keyboard reaches the search, the choices, both lists and the button; Narrator reads each row as one sentence and tells the result of a search.
179. With the clock set 91 days ahead, on a test computer, the entries are gone after an hour, and Home still says when each task was last up to date.

**What is really on a drive (R-HLT-003, SCR-PLACE-01.E4, SCR-HIST-01.E4)**

180. "Check this drive" on an external drive with a backup and two checkpoints counts files and bytes and ends with "all fine"; the date is on the card, also after unplugging. The NAS has "Check this place".
181. One byte of a backed-up file is changed with a tool that keeps the date, and the computer is restarted: the check names the file. The same in a checkpoint names it with the date of the checkpoint.
182. The same without a restart, directly after a copy: note whether Windows answers from its memory.
183. A file edited on the drive, one open in Word, one that is stored online only, and one changed in the original are not named as damaged.
184. "Copy them again" repairs the file of the backup; the damaged one is under "Recently removed". With an original that was edited since, it says why it copied nothing.
185. "Stop" acts at once, also in a file of many gigabytes; after a restart of the computer "Go on" continues at the number shown.
186. The drive is pulled out, and the NAS switched off, during a check: the card says so, no file is named, and "Go on" works after connecting it again.
187. A drive with bad sectors (or a test device that reports them): the file is named as not readable, and the check goes on. Note how long Windows takes for each error.
188. "Update now", a restore and "Unplug" during a check of large files: each begins after 10 seconds at most, the card says "Waiting", and the check goes on after the run.
189. On battery the computer goes to sleep during a check, and the check continues or says why it ended; on mains power it stays awake.
190. With the clock set 7 months ahead, on a test computer, one notification comes for each drive, also for one that is away, and not again after an hour or a restart. A click opens "Drives and places".
191. Card and history are readable at 150% and with the largest text size; the keyboard reaches both buttons and all lists, the focus stays on the button when it becomes "Stop", and Narrator tells the progress and the result.

**What would happen (R-RUN-003, DLG-TASK-01, SCR-TASK-01.E4)**

192. "Show me first" on the page of a backup lists what "Update now" then does; after "Close" the folders, "History" and the status on Home are as before. A checkpoint task has no such button.
193. Two folders that were never matched, and 60 deleted files: the dialog says what would be asked, "Do this now" leads to that question, and nothing was changed before the answer.
194. A file added, and one deleted, while the dialog is open: "Do this now" goes by the new state, and "History" shows it.
195. A task of 100,000 files or more: the window stays usable while it compares, the list opens at once and scrolls smoothly by wheel and keyboard, and the filter answers without a noticeable wait. Note how long the comparison takes on an external drive and on the NAS.
196. "Update now" of another task on the same drive, and "Unplug", while it compares: the run goes first and the dialog says that it waits; the drive is let go at once and the dialog says that it is away.
197. "Stop", Esc and closing the window while it compares or waits: nothing goes on in the background, and the next run starts at once.
198. A drive with too little room, one that is not connected and a folder without permission: each says what is wrong and what to do.
199. At 150% and with the largest text size the buttons are reachable; the keyboard reaches the choice, the list and the buttons; Enter on "Close" closes; Narrator reads each row as one sentence and tells the progress and the result. The dialog of a large change looks as before: it shares its colours and greatest height with this one now.

**Settings and a new computer (R-DAT-001.C4 to C6, C9 to C13, R-SCN-001.C10, C11, SCR-SET-01, DLG-SET-01, DLG-SET-02)**

200. The days for new tasks are suggested in the next setup; tasks that exist keep theirs.
201. `*.iso` is added and removed with keyboard and mouse; a folder name is accepted; `*`, `*.*`, `a\b` and an empty name are refused with a reason that Narrator reads.
202. A name is left out that has files in a backup and in two folders that are kept the same: the files stay on all sides after the next runs, and "Get files back" says "not known" for them.
203. The same name is taken off again, after one file was changed on one side, one on both and one was deleted: the backup copies and removes as always, the two folders ask about those that differ, and no older version replaces a newer one.
204. Within a minute after a task was made, `.backsync-drive` on the drive, hidden, has the file `settings-….json`, readable in a text editor. No `.backsync-part` file is beside it.
205. The drive is pulled out, and unplugged with "Unplug", right after a setting was changed: BackSync says nothing, "Unplug" is not held up, and the copy is there after connecting it again. A write-protected drive leaves only a line in the log.
206. A drive that sleeps is not woken by the look every 30 seconds.
207. R-DAT-001.TC-M2: a second Windows computer with another user name and drive letter loads the settings; the drive's folder is found, the original is asked for, all tasks are paused, and a backup with an empty original asks before it removes anything.
208. A copy with an address on the NAS: Windows does not ask for a sign-in before "Load" was clicked.
209. A copy that was cut short in a text editor, and one with `"format": 99`: the dialog says which drive has it, and nothing is loaded.
210. The report shows no name of a folder, file, task or drive, and is saved where the user says. The licences can be read to the end, and the address of the Windows SDK terms is right.
211. The settings and both dialogs are readable at 150% and with the largest text size; the keyboard reaches everything, Esc closes the dialogs, and Narrator tells problems and results.

**Installing, updating, removing and starting with Windows (R-RUN-004, R-RUN-001.C1, C8 to C10, SCR-SET-01.E1, DLG-SET-03, DLG-SET-04)**

212. The steps of the page "Installing, updating and removing", from a clone, with an ordinary account: no question for an administrator appears, the numbers of files and the size are about those made on the Mac, and BackSync's window opens.
213. The folder made on the Mac, copied over, installs and runs too. `BackSync.exe` has its icon and version in File Explorer.
214. Note what Windows says at the first start of a folder published on the PC, and of one that came as a download: SmartScreen, Smart App Control, the virus scanner.
215. Settings of Windows, Installed apps: BackSync is there with icon, version and size. The Start menu has it, and the link opens the window.
216. Sign out and in: only the icon appears, no window, and a due backup runs. Task Manager shows one BackSync.
217. With BackSync running, `BackSync.exe --tray` does nothing visible, and the link in the Start menu shows the window.
218. Switch BackSync off in Settings, Apps, Startup, and in Task Manager: BackSync's settings say that it is off in Windows, the button opens the right page, and after a sign-in it does not start. Read the first byte of `StartupApproved\Run` in both states and note it.
219. Switched off that way, then updated and started: it is still off. The same after switching it off in BackSync.
220. Switch it on again in Windows: BackSync's settings follow when they are opened.
221. Rename the installed folder and start `BackSync.exe` in it: Home and the settings say that it does not start any more. Installing again puts it right.
222. `dotnet run --project src/BackSync` shows the state of the entry and cannot change it. `--install` from a `bin` folder says that it is not complete.
223. With a damaged `backsync.db`, a start with `--tray` opens the window.
224. Update while a large file is copied: BackSync ends, no `.backsync-part` file stays, the new one is beside the clock and the run goes on.
225. Update during a check of a drive: "Go on" continues it. Update while files are put back: what is done is undamaged, and the dialog had said that the rest must be started again.
226. Update with the dialog for choosing a folder open, and with one of BackSync's own dialogs open: it ends, or the update says after a minute that it does not and leaves all as it was.
227. "Cancel" and Esc while it copies: the old version still runs, and no `BackSync.new` stays.
228. Keep a file of the installed folder open in another program during an update: it says that it failed, and the old version runs again.
229. Cut the power, or end the process, during an update; then start the new version with `--install` again: it puts things in order.
230. An older version, started with `--install` over a newer one, refuses.
231. An own file in the program's folder is still there after an update.
232. Uninstall from the settings of Windows, box empty: the text about backups is clear; program, link, start entry and list entry are gone, `%LOCALAPPDATA%\BackSync` is there. The backup, `.backsync` and the originals have the same files as before.
233. Install again after that: the same tasks go on.
234. Uninstall with the box ticked: `%LOCALAPPDATA%\BackSync` is gone, unless it holds a file of the user's own.
235. The script that deletes the program shows no window, leaves nothing in `%TEMP%`, and keeps an own file in the program's folder.
236. Uninstall while a copy runs: no `.backsync-part` file stays.
237. All of this with a user name that has a space, an accent, `&` or `%`: the paths of the entry, the link and the script are right.
238. BackSync started as administrator, then an update by an ordinary start: note what happens. It should say that BackSync does not end.
239. Both dialogs at 150%, in a contrast theme and with the largest text size; keyboard only; Narrator reads the title, the progress and the result.

**A file in use while the place is away (R-RUN-002.C10)**

240. A task on request leaves out a document that is open in Word. The document is closed and the drive unplugged within a minute; two minutes later the drive is connected again. The document is copied within 10 seconds after the drive is noticed, once, and nothing runs when the drive is unplugged and connected again. The same with a NAS that is switched off and on.

The points that need a chosen folder, a drive or a two-way sync can now be tried with a task made in the setup. What Windows
itself answers in point 67 still needs a small test program.
