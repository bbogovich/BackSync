# 6. Back up to more than one drive

One folder, two drives: one stays at home, the other lives somewhere else in case of fire or theft. Usually only one of them is connected.

## Before you start

- Have a live backup from [Tutorial 5](05-live-backup.md).
- Connect the second drive. It may also be a network drive, as long as it can be reached on this network.
- A drive that leaves the house can be stolen. Consider turning on BitLocker for it in Windows; BackSync waits until such a drive is unlocked.

## Steps

1. Open the task on Home and click **Change**, then **Add another drive**.
2. Pick the folder on the second drive and name the drive, for example "Off-site drive".
3. Tick **This drive is kept somewhere else**. The reminder becomes 45 days, so BackSync does not nag about a drive that is meant to be away.
4. Click **Start**. The second drive gets its own first copy.
5. When it is done, choose **Unplug Off-site drive** and take it to its place.
6. About once a month, bring it back and plug it in. That is all: wait for "Off-site drive is up to date", unplug it, and take it away again.

## What BackSync is doing

1. It keeps a separate memory for each drive, so it knows what each one has missed.
2. A drive that returns after two months gets everything at once, deletions included.
3. It tells the drives apart by marker and serial number. Even two drives of the same make, with the same partition name, are never confused.
4. Each drive has its own date and its own reminder.

## How you know it worked

The task shows one line per drive, each with its own date.

```mockitdown pack="fluent" device="fit" chrome="none" title="Family photos on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.right")
      Text("Family photos").font(.headline)
      Text("Keep a backup up to date").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "Up to date · today, 18:31")
    }
    PlaceLine(icon: "windows.network", name: "NAS · Family photos", kind: "ok", state: "Connected")
    PlaceLine(icon: "local.disk", name: "Home drive", kind: "ok", state: "Up to date today")
    PlaceLine(icon: "local.disk", name: "Off-site drive", kind: "away", state: "Away · updated 12 days ago")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| "The Off-site drive was last updated 52 days ago" | Time to bring it home. The backup on it is still good, only old. |
| Both drives are connected at once | Fine. Both are updated. |
| A drive broke and you bought a new one | Connect the new one and choose "A new drive that replaces Off-site drive". It gets a complete copy. |
