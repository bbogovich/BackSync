# 12. The complete setup for a laptop, a NAS and two drives

This puts the earlier tutorials together into full protection: two copies at home, one elsewhere, and a way back to older versions.

## Before you start

- About an hour of your time, spread over a few days. The first copies run by themselves.
- Two USB drives, named here "Home drive" and "Off-site drive".
- The drive on the NAS that holds the full copy made by the WD software is separate. BackSync neither uses nor checks it.

## Steps

1. **First the files that exist only on the NAS.** Set up a live backup of them to Home drive ([Tutorial 7](07-nas-backup.md)). Let it finish: until then these files have a single copy.
2. **Then the laptop.** Set up a live backup of the laptop folders to Home drive ([Tutorial 5](05-live-backup.md)). Do this before bringing the laptop and the NAS together, so that you have a safety copy of the laptop as it is.
3. **Save a checkpoint** of the laptop folders and of the NAS copy of them ([Tutorial 8](08-checkpoint.md)).
4. **Bring laptop and NAS together** and keep them the same ([Tutorial 2](02-laptop-and-nas.md)).
5. **Add Off-site drive** to both backups ([Tutorial 6](06-several-drives.md)), let it finish, and take it away.
6. **Set the checkpoints to Every month.**

## What BackSync is doing

1. Laptop and NAS exchange changes in both directions.
2. The laptop folders are backed up straight from the laptop, not by way of the NAS. If the NAS fails, that backup goes on.
3. The NAS-only folders are backed up from the NAS through the laptop.
4. Each drive has its own memory and its own reminder.
5. The full copy of the NAS is not watched by BackSync. Once a month, open its drive and look for a file you changed recently. If it is missing, the WD software has stopped again.

## How you know it worked

| If this happens | Your files are still on |
|---|---|
| The laptop is lost or breaks | NAS, Home drive, Off-site drive |
| The NAS breaks | Laptop and both drives; the NAS-only folders on both drives |
| Home drive breaks | Laptop, NAS, Off-site drive; the checkpoints on it are lost |
| Fire or theft at home | Off-site drive, as of its last visit |
| You deleted a file last week | Recently removed |
| You spoiled a file in spring | The checkpoints |

```mermaid
flowchart LR
  L["Laptop folders"] <-->|kept the same| N["NAS: the same folders"]
  M["NAS-only folders"] -->|live backup| H
  M -->|live backup| O
  L -->|live backup| H["Home drive"]
  L -->|live backup, monthly visit| O["Off-site drive"]
  L -->|checkpoint every month| C["Checkpoints on Home drive"]
  M -->|checkpoint every month| C
```

## If something is different

| You see | What it means and what to do |
|---|---|
| It is too much for one evening | Stop after step 1 or 2. Each step is useful by itself. |
| There is not enough room on Home drive | Leave the checkpoints for a third, larger drive, or make checkpoints of the most important folders only. |
