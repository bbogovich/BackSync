---
id: TC-2
title: Announcements, refusals and other partitions
verifies: [C4, C6, C7, C8, C9, C10]
---

Given a run on a drive, when Windows announces its removal, then the current file is given up, the handles are closed before the answer, and nothing touches the drive afterwards.
Given work that does not end, when Windows announces the removal, then the answer comes after 5 seconds.
Given work that has not ended 10 seconds after the current file was given up, then Windows is not asked and the drive counts as in use.
Given two partitions on one device and a run on each of them and on another drive, when one partition is unplugged, then only the runs on that device stop.
Given a refused or failed eject, a cancelled removal, or a drive still listed 30 seconds after the announcement, then a run can start on it again.
Given a look at the places while Windows is asked to eject, then the look waits and reads nothing from the drive.
Given a watched folder on a drive with nothing being copied, when the user unplugs the drive or Windows announces its removal, then the watcher is closed before Windows is asked or answered; when the drive is not released, it is watched again.

Automated in `tests/BackSync.Core.Tests/DriveWorkTests.cs` and `ChangeFinderTests.cs`, with a made-up Windows and clock.
