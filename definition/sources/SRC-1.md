---
id: SRC-1
title: "BackSync: the developer's description"
recorded: 2026-12-25
---

> The project is a desktop application that minimizes to the taskbar, primariy for Windows, built as a .NET app, made for a specific user to match their personal requirements.
> Intention of the application is to allow automatic synchronization between folders both locally and over network shares for mirroring
> App must allow user to select folders to mirror and what folder they should be synchronized with
> User wishes to be able to mirror to multiple external hard drives.  This is problematic on Windows since drive letters vary, so will need to identify by partition name and drive's serial number to make sure the correct external drive is recognized
> The app should monitor for changes passively in the background for changes in the local and remote copies.
> The files being synchronized are usually on a network share, which is being mirrored to a local usb drive to keep an up to date backup.  the local drive is not always available.
> For internal drive, this is a basic file sync between two folders.
> Use cases are mirroring and backup.
> Local folder synchronized with a folder on another folder at an arbitrary location  or network share for mirroring, where the non-local resource is not always availablle.  When a file is changed on either location, the other is updated to reflect the change.
> Local folder synchronized with another folder for backup.  The backup will be on an external USB drive or network share.  One-directional sync, the backup always reflects the current state of the source folder.
> Local folder backed up to another location without ongoing synchronization, for fixed backup checkpoints that can be used to restore older versions of files at that point in time.  For these, user needs to be able to select from files that have been modified or were deleted locally and allow them to be restored from the backup drive.
> This needs to be presented in a manner understandable by a user with limited technical knowledge with options given obvious names
> Effectively this is the equivalent of a rsync wrapper that presents the relevant options in an understandable way, but rsync is not present on windows so the app fills the gap.
> 
> So the use cases are:
> 
> 2-way mirroring between local folders
> 2-way mirroring between local folder and network drive
> 2-way mirroring between local folder and external usb drive that is not guaranteed to be connected
> 2-way mirroring between network drive and usb drive
> 1-way live backup
> 1-way live backup to more than one drive, most of the time only one connected at a time
> 1-way frozen backup
> 1-way live backup between network share (NAS) and an external usb drive connected locally.
> Restore from frozen backup
> 
> Mirroring, backup can be either passive background jobs or done on demand.
> 
> Complications come from inconsistent drive letters when usb devices are conneted to a windows device.  The drives need to be accurately identified so that sync identifies them correctly regardless of the order that usb devices are plugged in.
> 
> Analyze requirements, evaluate against common solutions and best practices.  The user's specifc environment:
>  - Windows 11 laptop
>  - Old Western Digital MyCloud home NAS drive with unreliable usb backup
>  - User typically stores files both locally and on the NAS, copies get out of sync
>  - User wishes to do live synchronization with both the NAS and external hard drives so that two backups exist
>  - User wishes to be able to periodically sync with a second external network drive that will serve as an off-site backup
>  - Most of the time the laptop is on the same network as the NAS and the external backup drive is connected
>  - When user is away, they will not have connectivity to NAS or have the external backup drive, so a "catch-up" sync is needed
>  - User has a second computer, a Macbook, which occasionally modifies files on the NAS that may be synched with the Windows local laptop as well, but this is rare.  The usual scenario is that relevant files are only being modified on the Windows laptop either locally or directly against the NAS
>  - User stores some content only on the NAS, so it is not just a backup system and those folders need to be able to be included in backup to the external usb drive
>  - NAS has an external drive attached that can be used to back up the entire drive, but the Western Digital software on the device is unreliable and cannot be trusted to follow its expected daily schedule.  On inspection today, it was found that the device had not actually backed up its content in nearly four years despite being configured to run nightly ad midnight.  The backup from NAS to an external USB drive connected to the laptop is a workaround for the NAS software deficiencies.
> 
> Populate definition, design, specification based on analysis, include mockups and a set of sample tutorials on how to interact with the software for each usage scenario to accomplish the user's goals.  Include clear explanation in tutorials of the workflow and what processes are being performed by the application.
> 
> Conflict resolution in mirrored folders is very unlikely since it's effectively a single user environment with files always being edited in the primary location.  If a conflict occurs, then sync for that file should await user confirmaion of which version is correct, and a notification displayed for the taskbar-minimized application to allow user to decide how to handle them.
> 
> App should autodetect when one of the external sync usb drives is connected.
