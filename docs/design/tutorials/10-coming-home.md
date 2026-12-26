# 10. Come home after a trip

You worked on the laptop for a week, without the NAS and without the backup drive. Here is what happens when you come back.

## Before you start

- Automatic tasks from the earlier tutorials.
- Nothing to prepare. Away from home, BackSync shows the moon and waits.

## Steps

1. Open the laptop at home. It joins the network by itself.
2. Connect the backup drive.
3. Look at the icon beside the clock: the circling arrows mean that BackSync is catching up. You can work normally.
4. Wait for the notification that the drive is up to date.
5. If a notification says that a file has two versions, see [Tutorial 11](11-conflict.md).

## What BackSync is doing

1. It finds the NAS and makes sure, by its marker, that it is the right one and not a stranger's network drive in a hotel.
2. It looks through the laptop folder and the NAS folder and compares each with its memory of the last time they agreed. It finds everything that changed, also while BackSync or the laptop was switched off.
3. Changes from your trip go to the NAS. Changes made on the NAS meanwhile, by the MacBook for instance, come to the laptop.
4. Only then does it update the backups, so that the drive gets the final files.
5. A file changed on both sides waits for you. Everything else goes ahead.

## How you know it worked

Home reads **All your folders are up to date**, and History has an entry such as "Caught up: 9 files to the NAS, 2 to the laptop".

```mockitdown pack="fluent" device="fit" chrome="none" title="Catching up on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.triangle.2.circlepath")
      Text("Documents").font(.headline)
      Text("Keep two folders the same").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "busy", text: "Catching up · 6 of 11 files")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Documents", kind: "ok", state: "Here")
    PlaceLine(icon: "windows.network", name: "NAS · Documents", kind: "ok", state: "Back after 6 days")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| It takes a while | After a long trip there is more to compare. Home shows how far it is. |
| One task is still waiting | Its drive is not connected. The card names it. |
| You want to start it yourself | Choose **Update everything now** in the icon's menu. |
