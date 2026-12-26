# 5. Keep a live backup of a folder

A copy of your files on a USB drive that always shows the folder as it is now. If the laptop is lost, the files are on the drive.

## Before you start

- Connect the drive. It should have clearly more free room than the folder needs.
- exFAT and NTFS drives both work. BackSync warns when a drive cannot hold large files.
- Before you pull out a drive, choose **Unplug** in BackSync. This matters most for exFAT drives.

## Steps

1. Click **Add a task** and choose **Keep a backup up to date**.
2. Pick *The folder to protect*, then *Where the backup goes*. BackSync suggests a folder on the drive named after the task.
3. Give a new drive a name such as "Home drive".
4. Leave **Automatically** selected, and leave the reminder at 7 days.
5. Read the summary. Note the sentence on what BackSync will never do: it never changes the original folder. Click **Start**.

## What BackSync is doing

1. It copies the whole folder once. Each file is written under a temporary name, checked, and only then given its real name. A drive pulled out half way leaves no damaged files under real names.
2. After that it copies only what changed, within about a minute.
3. A file you delete is removed from the backup too, because the backup shows the folder as it is now. BackSync keeps it aside for 30 days.
4. If a very large part of the files suddenly disappears or changes, it stops and asks before touching the backup.
5. It notes when the backup was last completely up to date. After 7 days without success it tells you, every day, until it is solved.

## How you know it worked

Open the drive in File Explorer: the folder looks exactly like the original. You can read it on any computer, without BackSync.

```mockitdown pack="fluent" device="fit" chrome="none" title="Documents backup on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.right")
      Text("Documents backup").font(.headline)
      Text("Keep a backup up to date").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "Up to date · 2 minutes ago")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Documents", kind: "ok", state: "Here")
    PlaceLine(icon: "local.disk", name: "Home drive", kind: "ok", state: "Connected")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| "Up to date except 3 files" | Open the task to see which and why. A file open in another program is copied as soon as it is closed. |
| "Did you mean to remove 340 files?" | Many files disappeared at once. If that was not you, click **Put them back**. |
| "38 files are not on this laptop" | OneDrive keeps them online only. In File Explorer, choose "Always keep on this device" for them. |
