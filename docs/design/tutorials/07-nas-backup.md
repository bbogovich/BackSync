# 7. Back up the NAS to a USB drive

Some folders exist only on the NAS, and the backup built into the NAS cannot be trusted. The laptop takes over: it reads the NAS and writes to a drive connected to the laptop.

## Before you start

- Be at home with the drive connected to the **laptop**, not to the NAS.
- Do this first for folders that exist nowhere else. They have no other copy today.
- Pick the folders that matter, not the whole NAS. The full copy of the NAS is made by the WD software on its own drive.
- The first run copies everything and takes the longest. Keep the laptop plugged in until it is done.

## Steps

1. Click **Add a task** and choose **Keep a backup up to date**.
2. For *The folder to protect*, choose **NAS** and pick the folder. BackSync shows "Only on the NAS, not on this laptop".
3. For *Where the backup goes*, pick the drive.
4. Leave **Automatically** selected, read the summary and click **Start**.
5. Repeat for each NAS folder you want to protect.

## What BackSync is doing

1. The laptop reads each file over the network and writes it to the drive. No copy stays on the laptop, so it needs no free room there.
2. It works whenever the NAS and the drive are both connected to the laptop, by network and by USB.
3. It looks through the NAS folder every 15 minutes and copies what changed, including changes made by the MacBook.
4. The small files a Mac leaves behind, such as `.DS_Store`, are left out.
5. It never writes to your NAS files. It only adds its small hidden `.backsync` folder, to be sure that it is looking at the right place.
6. If the NAS disappears, BackSync does not conclude that the files were deleted. The backup stays as it is.

## How you know it worked

The task shows **Up to date** with today's date. If it ever stops working, the date gets old and BackSync warns after 7 days. Four silent years cannot happen again.

```mockitdown pack="fluent" device="fit" chrome="none" title="NAS backup on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.right")
      Text("NAS family archive").font(.headline)
      Text("Keep a backup up to date").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "busy", text: "Copying 812 of 2,140 files")
    }
    PlaceLine(icon: "windows.network", name: "NAS · Archive", kind: "ok", state: "Connected")
    PlaceLine(icon: "local.disk", name: "Home drive", kind: "busy", state: "About 6 minutes left")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| "No backup yet" | The first run has not finished. Leave the laptop on, at home, with the drive connected. |
| Some files are listed as not copied because of their name | A Mac allows names that Windows does not. Rename them on the Mac. |
| You want proof | **Drives and places** has **Check this place** on the card of the NAS. It reads every file and compares it with what was copied. |
