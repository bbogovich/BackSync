# 3. Keep a laptop folder and a USB drive the same

You carry a USB drive between places and want to work on the laptop or straight on the drive. The drive is often not connected, and that is fine.

## Before you start

- Connect the drive.
- Think about which you need: this task repeats changes **both ways**. If you never edit files on the drive, a [live backup](05-live-backup.md) is the better choice.

## Steps

1. Click **Add a task** and choose **Keep two folders the same**.
2. Pick the laptop folder, then the folder on the drive.
3. If the drive is new to BackSync, give it a name such as "Travel drive". Click **Continue**.
4. Go on as in [Tutorial 2](02-laptop-and-nas.md) if both folders contain files. Leave **Automatically** selected, read the summary and click **Start**.
5. When it is done, click the icon beside the clock with the right button and choose **Unplug Travel drive**. Wait for "You can unplug Travel drive now".

## What BackSync is doing

1. It writes a hidden marker on the drive and notes the partition name and the serial numbers. From then on it knows the drive on any port and under any letter.
2. While the drive is connected, changes go both ways, as in Tutorial 1.
3. While the drive is away, nothing happens and nothing is lost. BackSync does not see an absent drive as an empty folder.
4. When the drive returns, BackSync compares both sides with its memory. Changes on the laptop go to the drive, and changes on the drive go to the laptop.

## How you know it worked

Unplug the drive and change a file on the laptop. Plug the drive in again: a notification says that it is up to date.

```mockitdown pack="fluent" device="fit" chrome="none" title="Travel folder on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.triangle.2.circlepath")
      Text("Travel folder").font(.headline)
      Text("Keep two folders the same").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "away", text: "Waiting for Travel drive")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Travel", kind: "ok", state: "Here")
    PlaceLine(icon: "local.disk", name: "Travel drive", kind: "away", state: "Away since yesterday")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| "Is this Travel drive?" | Something about the drive changed, for instance it was formatted or copied. Answer the question; until then nothing is copied. |
| "Budget.xlsx has two versions" | You changed the file on the laptop and on the drive in the meantime. See [Tutorial 11](11-conflict.md). |
| "Another program is using the drive" | Close programs that have files open on it and try again. |
