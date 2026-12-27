---
id: SCR-HIST-01
title: History
status: active
version: 0.3.26
rev: 2
maturity: draft
area: HIST
order: 140
kind: screen
serves: [F-HLT-2]
satisfies: [F-HLT-2.AC1, F-HLT-2.AC2]
w: 1034
h: 636
hash: 094034d12bb4
pins: [definition@0.4.3]
refs: [SCR-HOME-01]
---

E1: Search | — | "Search for a file" finds files by any part of their name or path, without regard to case, and runs by the name of their task, folder or drive; each file found is a row with what happened to it, so that the list reads as its story
E2: Filter | — | "Only problems": what was skipped, stopped, failed or had to wait; and one task or all, also tasks that were removed, by their last name
E3: Entries | what happened in the last 90 days | a table with "When", "Task" and "What happened", one sentence each, the newest first; a dash when no task is concerned; choosing a row lists its files (E5)
E4: Check result | the latest check, and that of every other drive with damaged files | "41,870 files read, all fine", with how many could not be compared; or how many are damaged or missing and a table with "File", "Where" and "What is wrong", with "Copy them again" when a file of a backup is among them; files of a checkpoint are only named, and a sentence says why; afterwards how many were copied, and a table of those that were left, each with the reason; a check that is not complete says so and lists what it found so far
E5: Files of the chosen entry | the row chosen in E3 | the sentence of the entry, and under it one sentence for each file, with the reason for one that was skipped; for a checkpoint only the files that were left out, and a sentence says that the checkpoint holds the others
S1: state empty: → "Nothing has happened yet"
S2: state no match: → "No file with that name in the last 90 days"
S3: state filtered: no entry fits E2 → "Nothing here fits what you chose above."
S4: state too many: more than 5,000 files have the name → a sentence says that only the latest were looked at, and to type more of the name
S5: state unreadable: → a sentence says so, and to open the page again
I1: entry: "History" on SCR-HOME-01, in the same window, with Back at the top; the page shows what had happened when it was opened
I2: "Save as a file…" asks for a place and writes the entries that are listed as plain text, each with its full date; a sentence says that the text contains names of files and folders; one that cannot be saved is told
A1: entries are a list with the time first; each row, and each file of E5, is read as one sentence
