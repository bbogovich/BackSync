# 8. Save a checkpoint

A checkpoint freezes a folder as it is today. Whatever happens to the files later, the checkpoint keeps today's versions. Save one before a big clean-up, or every month.

## Before you start

- Connect the drive for the checkpoint.
- Each checkpoint is a full copy and needs the full space: 2 GB of files need 2 GB every time. BackSync shows the amount before you start.

## Steps

1. Click **Add a task** and choose **Save a checkpoint**.
2. Pick the folder and the drive.
3. Choose **Every month**, or **Only when I ask**.
4. Read the summary and click **Start**. The first checkpoint is saved now.
5. For another one at any time, click **Save one now** on Home.

## What BackSync is doing

1. It makes a new folder on the drive, named after the date and time, such as `BackSync Checkpoints\Family photos\2026-12-01 2015`.
2. It copies every file, also those that have not changed. Each checkpoint is complete by itself, so damage to one never affects another.
3. It writes a list of all files with a fingerprint of each, and only then marks the checkpoint as finished.
4. It never touches a finished checkpoint again. It does not delete old ones, not even when the drive is full; that is your decision.
5. With **Every month**, it saves the next one when a month has passed and the drive is connected. If the drive was away for several months, it saves one, not several.

## How you know it worked

The task lists the checkpoint with its date, number of files and size.

```mockitdown pack="fluent" device="fit" chrome="none" title="Checkpoints on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "camera")
      Text("Family photos").font(.headline)
      Text("Save a checkpoint").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "Last checkpoint 1 December 2026")
    }
    PlaceLine(icon: "windows.network", name: "NAS · Family photos", kind: "ok", state: "Connected")
    PlaceLine(icon: "local.disk", name: "Home drive", kind: "ok", state: "Connected")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| The checkpoint is not in the list | The drive was removed too early, or the run was stopped. Connect the drive, and BackSync removes what is left of it. Then click **Save one now**; with **Every month**, BackSync saves a new one by itself, an hour later at the earliest. |
| "without 2 items" | Two files could not be copied, for example because they were open in another program. The checkpoint has all the others. |
| "Not enough room" | Delete an old checkpoint on the task's page. This cannot be undone, so BackSync asks first. |
| You are tempted to edit a file inside a checkpoint | Do not: it would no longer show what the folder was like on that day. Files there are marked read-only for this reason. Use **Get files back** to get a copy to work on. |
