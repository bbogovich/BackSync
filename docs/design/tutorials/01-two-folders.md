# 1. Keep two folders on the laptop the same

You have a folder on the laptop and want an identical one in another place on the same computer, for example on a second internal disk. You can work in either.

## Before you start

- Know where both folders are. The second one may be empty or not exist yet.
- Neither folder may be inside the other.

## Steps

1. Click the BackSync icon beside the clock, then **Add a task**.
2. Choose **Keep two folders the same** and click **Next**.
3. Click **Choose…** next to *First folder* and pick the folder with your files. Do the same for *Second folder*.
4. Give the task a name you will recognise, such as "Projects". Click **Next**.
5. If both folders already contain files, BackSync compares them and shows what it found. Say what to do with files that differ ([Tutorial 2](02-laptop-and-nas.md) explains this step). Click **Next**.
6. Leave **Automatically** selected. Click **Next**.
7. Read the summary. If it says what you want, click **Start**.

## What BackSync is doing

1. It writes a small hidden folder named `.backsync` into both folders. That is how it recognises them later.
2. It copies the files that are missing on either side.
3. It writes down what both folders now contain. This memory is the key to everything that follows.
4. From now on Windows tells BackSync when a file changes. It waits until the file has been quiet for 5 seconds, so half-saved files are not copied.
5. For each change it asks its memory: which side is different from last time? That side is copied to the other. A file that disappeared on one side is removed from the other, and kept aside for 30 days.

## How you know it worked

Save a file in the first folder. Within a minute it is in the second. Delete it in the second, and it goes from the first.

```mockitdown pack="fluent" device="fit" chrome="none" title="Projects on Home"
import WinUI
import "backsync/shell"

VStack {
  Panel(width: 620) {
    HStack(spacing: 8) {
      Image(systemName: "arrow.triangle.2.circlepath")
      Text("Projects").font(.headline)
      Text("Keep two folders the same").foregroundStyle(.secondary)
      Spacer()
      Status(kind: "ok", text: "Up to date · checked at 14:05")
    }
    PlaceLine(icon: "this.pc", name: "Laptop · Projects", kind: "ok", state: "Here")
    PlaceLine(icon: "this.pc", name: "Data disk · Projects", kind: "ok", state: "Here")
  }
}
.padding(12)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| "This folder is inside the other one" | They cannot be kept the same, because the copy would contain itself. Pick a folder outside the first. |
| A file was copied late | It was still open. BackSync tries again by itself. |
| You deleted something by mistake | It is deleted on both sides, but not gone. See [Tutorial 9](09-restore.md), "Recently removed". |
