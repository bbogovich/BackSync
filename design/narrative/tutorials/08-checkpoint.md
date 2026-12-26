# 8. Save a checkpoint

A checkpoint freezes a folder as it is today. Whatever happens to the files later, the checkpoint keeps today's versions. Save one before a big clean-up, or every month.

## Before you start

- Connect the drive for the checkpoint.
- On a drive formatted as NTFS, later checkpoints take little room, because unchanged files are shared between them. On other formats each one needs the full space. BackSync tells you which applies.

## Steps

1. Click **Add a task** and choose **Save a checkpoint**.
2. Pick the folder and the drive.
3. Choose **Every month**, or **Only when I ask**.
4. Read the summary and click **Start**. The first checkpoint is saved now.
5. For another one at any time, click **Save one now** on Home.

## What BackSync is doing

1. It makes a new folder on the drive, named after the date and time, such as `BackSync Checkpoints\Family photos\2026-12-01 2015`.
2. Files that have not changed since the last checkpoint are not copied again. Windows can let two folders share one stored file; each folder still looks complete.
3. It writes a list of all files with a fingerprint of each, and only then marks the checkpoint as finished.
4. It never touches a finished checkpoint again. It does not delete old ones, not even when the drive is full; that is your decision.
5. With **Every month**, it saves the next one when a month has passed and the drive is connected.

## How you know it worked

The task lists the checkpoint with its date, number of files and size.

```mockitdown pack="fluent" device="fit" chrome="none" title="Checkpoints on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "camera")
      Text("Family photos, monthly").font(.headline)
      Text("Save a checkpoint").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "Last one 1 December, 20:15")
    }
    PlaceLine(icon: "windows.network", name: "NAS · Family photos", kind: "ok", state: "Connected")
    PlaceLine(icon: "local.disk", name: "Home drive", kind: "ok", state: "4 checkpoints")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| "Unfinished" | The drive was removed too early. Connect it, and BackSync completes the checkpoint or removes it. |
| "Not enough room" | Delete an old checkpoint on the task's page. This cannot be undone, so BackSync asks first. |
| You are tempted to edit a file inside a checkpoint | Do not: the same stored file may belong to several checkpoints. Files there are marked read-only for this reason. Use **Get files back** to get a copy to work on. |
