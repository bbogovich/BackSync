# 4. Keep a NAS folder and a USB drive the same

A folder on the NAS and a folder on a USB drive should match, whichever of them was changed. Nothing is stored on the laptop; it does the work.

## Before you start

- Be at home with the drive connected.
- If the drive is only a safety copy, use a [live backup of the NAS](07-nas-backup.md) instead. Two-way is right only when files are also edited on the drive.

## Steps

1. Click **Add a task** and choose **Keep two folders the same**.
2. Pick the NAS folder as *First folder* and the folder on the drive as *Second folder*.
3. Work through the comparison if both contain files.
4. Choose **Automatically**, or **Only when I ask** if you prefer to decide the moment. Read the summary and click **Start**.

## What BackSync is doing

1. The laptop reads from the NAS and writes to the drive, and the other way round. Every file passes through the network, so a first run of many gigabytes can take hours.
2. The task runs only while both the NAS and the drive are connected.
3. Changes on the NAS are found by looking through the folder every 15 minutes, and changes on the drive at once.

## How you know it worked

Home shows both places and **Up to date**.

```mockitdown pack="fluent" device="fit" chrome="none" title="Shared music on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.triangle.2.circlepath")
      Text("Shared music").font(.headline)
      Text("Keep two folders the same").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "busy", text: "Copying 1,204 of 3,310 files")
    }
    PlaceLine(icon: "windows.network", name: "NAS · Music", kind: "ok", state: "Connected")
    PlaceLine(icon: "local.disk", name: "Travel drive", kind: "ok", state: "Connected")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| It is slow | The NAS and the network set the pace. You can use the laptop meanwhile; closing the lid pauses the work, and it continues later. |
| It stopped half way | The NAS or the drive went away. What was copied stays, and the rest follows when both are back. |
