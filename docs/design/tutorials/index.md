# Tutorials

One guide for each thing you may want to do. Each has the steps, an explanation of **what BackSync is doing**, how to see that it worked, and what to do when something is different.

> BackSync is being built. These tutorials describe how it is designed to work, and their pictures are drawings.

## Which one do I need?

| I want to… | Tutorial |
|---|---|
| have the same files in two folders on this computer | [Keep two folders on the laptop the same](01-two-folders.md) |
| have the same files on the laptop and the NAS | [Keep a laptop folder and a NAS folder the same](02-laptop-and-nas.md) |
| work on the laptop and on a USB drive | [Keep a laptop folder and a USB drive the same](03-laptop-and-usb.md) |
| have the same files on the NAS and a USB drive | [Keep a NAS folder and a USB drive the same](04-nas-and-usb.md) |
| have a current copy in case the laptop breaks | [Keep a live backup of a folder](05-live-backup.md) |
| have that copy on two drives, one kept elsewhere | [Back up to more than one drive](06-several-drives.md) |
| protect files that are only on the NAS | [Back up the NAS to a USB drive](07-nas-backup.md) |
| freeze a folder as it is today | [Save a checkpoint](08-checkpoint.md) |
| get a deleted or older file back | [Get files back](09-restore.md) |
| know what happens after a trip | [Come home after a trip](10-coming-home.md) |
| answer "this file has two versions" | [Decide between two versions of a file](11-conflict.md) |
| protect everything, from the beginning | [The complete setup for a laptop, a NAS and two drives](12-whole-home.md) |

## Four things worth knowing

**The three kinds of task differ in what happens when you delete a file.**

| Task | You delete a file | You change a file |
|---|---|---|
| Keep two folders the same | It is deleted on the other side too | The other side gets the new version |
| Keep a backup up to date | It is deleted from the backup too | The backup gets the new version |
| Save a checkpoint | The checkpoint still has it | The checkpoint still has the old version |

**There is a 30-day safety net.** Whatever BackSync itself removes or replaces is kept aside for 30 days under **Get files back ▸ Recently removed**. Files you delete in a folder without any task are not covered.

**BackSync knows a drive by its marker and serial number,** never by its letter. Plug drives in where and when you like.

**It asks when it is unsure.** When it has nothing to ask and nothing to warn about, it stays quiet.
