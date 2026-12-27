# 11. Decide between two versions of a file

This is rare. It happens when the same file was changed in both places before BackSync could copy either, for example on the laptop during a trip and on the NAS at home.

## Before you start

- Nothing is urgent: both versions stay as they are until you decide.

## Steps

1. Click the notification "Budget.xlsx has two versions", or the message at the top of Home.
2. You see both versions with their place, date and size. Click **Open** on each to look at them.
3. Click **Keep this one** under the right version. If both contain work you need, click **Keep both**.
4. Not sure? Click **Decide later**. The question stays on Home.

## What BackSync is doing

1. It noticed that both files differ from the last agreed version. Neither is simply "the newer copy" of the other, so it cannot know which you want.
2. It leaves both files alone and goes on with all the others.
3. After your answer it copies the chosen version to the other side and sets the other version aside for 30 days.
4. With **Keep both**, the second one gets a name such as "Budget (from NAS).xlsx", and both files are on both sides. You can then combine them yourself.

## How you know it worked

The question disappears from Home and the task reads **Up to date**.

```mockitdown pack="fluent" device="fit" chrome="none" title="Budget.xlsx has two versions"
import WinUI
import "backsync/shell"

VStack(alignment: .leading, spacing: 6) {
  HStack(spacing: 8) { Image(systemName: "arrow.triangle.2.circlepath"); Text("BackSync").font(.caption) }
  Text("Budget.xlsx has two versions").bold()
  Text("It was changed on the laptop and on the NAS. Choose which one to keep.")
}
.padding(14).frame(width: 380, alignment: .leading).background(.cardBg).border(.separator).cornerRadius(8)
```

## If something is different

| You see | What it means and what to do |
|---|---|
| One side says "Deleted" | The file was changed in one place and deleted in the other. Choose between keeping it and deleting it on both sides. |
| Many files are waiting | Tick **Do the same for the other files** before you choose. |
| You chose the wrong one | Open **Get files back**, then **Recently removed**. |
