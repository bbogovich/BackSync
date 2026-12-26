# 2. Keep a laptop folder and a NAS folder the same

Your documents are on the laptop and on the NAS, and over the years the two have become different. This brings them together once and keeps them together.

## Before you start

- Be at home, on the same network as the NAS.
- Open the NAS folder once in File Explorer, so that Windows knows the user name and password.
- Allow time for the first comparison: BackSync reads files that have the same name and size but different dates.

## Steps

1. Click **Add a task** and choose **Keep two folders the same**.
2. Pick the laptop folder as *First folder* and the NAS folder as *Second folder*. Click **Next**.
3. Wait while BackSync compares the two. It then shows four numbers: files that are already the same, files only on the laptop, files only on the NAS, and files that differ.
4. Click **Show** beside a number to see the files. Files that exist on one side only will be copied to the other. **Nothing is deleted in this step.**
5. For the files that differ, choose what should happen. With a handful, take **Let me decide one by one**. With hundreds, open a few to check, then take **Keep the newer one**.
6. Click **Next**, leave **Automatically** selected, read the summary and click **Start**.
7. If you chose to decide one by one, the files wait on Home. Go through them when you have time; [Tutorial 11](11-conflict.md) shows how.

## What BackSync is doing

1. It compares contents, not only dates. Two files with the same contents count as the same, even when one was copied years later.
2. It copies in both directions. A version you did not keep is set aside for 30 days.
3. It writes down the agreed state of both folders.
4. When you save on the laptop, the change goes to the NAS within a minute.
5. The NAS does not always report changes made by another computer. So BackSync also looks through the NAS folder every 15 minutes, or less often if that takes long. A change made on the MacBook therefore arrives within about 20 minutes.
6. When you leave the house it notes that the NAS is away, and waits.

## How you know it worked

Home shows **The same**, and both places as connected.

```mockitdown pack="fluent" device="fit" chrome="none" title="Documents on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.triangle.2.circlepath")
      Text("Documents").font(.headline)
      Text("Keep two folders the same").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "The same · checked 4 minutes ago")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Documents", kind: "ok", state: "Here")
    PlaceLine(icon: "windows.network", name: "NAS · Documents", kind: "ok", state: "Connected")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| Files you deleted long ago are back | At the first comparison BackSync cannot know that they were deleted. Delete them once more; from now on it remembers. |
| "The NAS did not accept the user name or password" | Open **Drives and places** and use the button there to sign in again. |
| "This NAS uses an older kind of connection that Windows blocks" | Recent versions of Windows 11 refuse connections without a password or signature. The help page explains the safe ways to solve it. BackSync does not change Windows security settings. |
| The NAS folder does not appear in the list | On a WD My Cloud Home, private folders are visible only when the WD Discovery program is running and signed in. Start it, then choose the folder under its drive letter. |
