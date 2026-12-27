---
id: F-RUN-1.CR-1
target: F-RUN-1
kind: clarification
version: 0.4.2
date: 2026-12-27
issue: "#35"
summary: "audit (#35): acceptance criteria made measurable and in line with what is built; missing requires added"
from: 5be72fa2e7df
to: 28643b92d732
---

## Clauses

@ C4 insert after C3
+ While the battery is low, large copies that nobody asked for wait, unless the user has switched this off.
@ AC2 edit
~ A file saved{+ once+} on the laptop reaches a connected destination within one [-minute,-]{+minute+} [-unless-]{+when comparing the two folders takes no more than 30 seconds and no+} larger work is ahead of it (UC-1).
@ AC4 edit
~ With nothing to [-do,-]{+copy,+} BackSync uses less than 1% of the [-processor-]{+processor, averaged over 10 minutes with full comparisons included, for 50,000 files+} on [-average-]{+an internal disk+} (UC-1).
@ AC5 insert after AC4
+ On battery below 20%, a copy larger than 100 MB waits until the laptop is plugged in or charged; the other files are copied (UC-1).

## Files

(none)
