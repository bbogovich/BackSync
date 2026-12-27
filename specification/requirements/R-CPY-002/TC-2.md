---
id: TC-2
title: Time and room
verifies: [C3, C4, C5, C9, C10]
---

Given keepDays 30, then a file is there after 30 days and gone after 31.
Given keepDays 0, then nothing is set aside.
Given a task that is gone or keeps nothing now, then its files are deleted after the days stored with them.
Given a file that a first match replaced in a task that keeps files for less than 30 days or not at all, then it is there after 30 days and gone after 31.
Given a task that keeps files for 7 days or not at all, then what an answer to a file question or "Put them back" set aside is there after 30 days and gone after 31; with keepDays 90 it is there after 90 and gone after 91.
Given such a file set aside with keepDays 90, when the task keeps 7 days now, then it is still there after 90 days.
Given a line of an earlier version, which does not say whether its keepDays stay, then the file is kept for the longer of the stored and the present keepDays.
Given a line without keepDays or time, or with a value that is not known, then its file is there after 30 days.
Given a full drive, then no set-aside file is deleted without the user's answer, and an offer names the oldest files that suffice, or none when they do not.
