# 9. Get files back

A file is gone, or was changed and you want the old one. There are two places to look.

## Before you start

- Did it happen in the last 30 days? Start with **Recently removed**.
- Is it longer ago, or are you unsure? Use a **checkpoint** from before it happened, and connect its drive.

## Steps

1. Open BackSync and click **Get files back**.
2. **The quick way:** choose **Recently removed**, search for the name, tick the file and click **Put back 1 file**.
3. **From a checkpoint:** choose the folder, then the date under *As it was on*.
4. Look under **Deleted**: these files were in the checkpoint and are gone today. Under **Changed** are files that are different today.
5. Select a file and click **Open the old version** to make sure it is the right one. Looking changes nothing.
6. Tick the files you want, or a whole folder with **Tick everything in …**, and click **Put back**. If you prefer to have the old version next to the present one, click **Put them in another folder…**.
7. Was it the wrong date? Click **Undo** beside the message. What you have changed since then stays.

## What BackSync is doing

1. It compares the list stored with the checkpoint with your folder as it is now.
2. It copies the chosen files out of the checkpoint and checks each one. A damaged one is not put back, and is named. The checkpoint itself stays as it is.
3. If a file with that name exists today, that version is set aside first. So a restore can itself be undone.
4. If the folder is also kept the same as another one or has a backup, the restored files are copied there as well, like any other change.

## How you know it worked

The message says "2 files are back", and they are in their old folder.

```mockitdown pack="fluent" device="fit" chrome="none" title="Files deleted since the checkpoint"
import WinUI
import "backsync/shell"

VStack(alignment: .leading, spacing: 10) {
  Table(columns: ["", "File", "What happened", "Then", "Now"], rows: [["☑", "2026\\Lake\\IMG_2207.jpg", "Deleted", "14 Aug 2026 · 4.1 MB", "—"], ["☑", "2026\\Lake\\IMG_2208.jpg", "Deleted", "14 Aug 2026 · 3.9 MB", "—"]]).frame(width: 620)
  HStack { Button("Open the old version"); Spacer(); Button("Put them in another folder…"); Button("Put back 2 files").buttonStyle(.accent) }.frame(width: 620)
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| The checkpoint you want is missing | It is on a drive that is not connected. A sentence names the place. |
| "Not known" beside a file, under **All files** | BackSync could not look at it now, so it does not call it deleted. The line says why. |
| Only "Put them in another folder" is offered | The original folder cannot be reached now, for example because the NAS is away. |
| A file is listed under "not put back" | The line says why, for example because a program is using it. Your present file is unchanged. |
| It says that a task will ask | So many files were replaced that the task wants to be sure. Choose there to replace them. **Put them back** would undo your restore. |
| You have a new computer | Install BackSync, connect the drive and click **Look on a drive…**, then choose the drive. BackSync only reads it. Tick files and put them in another folder. Or open the drive in File Explorer: checkpoints and backups are ordinary folders. To bring your tasks along too, use **Load from a drive…** in the settings. |
