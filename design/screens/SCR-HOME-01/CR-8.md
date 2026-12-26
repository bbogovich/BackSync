---
id: SCR-HOME-01.CR-8
target: SCR-HOME-01
kind: correction
version: 0.3.11
date: 2026-12-26
issue: "#13"
summary: "as built (#13): destinations run one after the other, and each has its own first run, status, sentence and button"
pins: [definition@0.4.1]
from: e49f053c7332
to: 1eee98635304
---

## Clauses

@ E1 edit
~ Attention bar | the most serious thing that needs the user | one sentence with what to do; a click opens it; further items are counted, "and 2 more"; what S6 says and [-a-]{+each+} late backup (S12) are [-both-]{+all+} shown, one under the other
@ E2 edit
~ Task card | one per task | name, purpose in words, and one line per folder or drive; a click opens [-SCR-TASK-01-]{+SCR-TASK-01; with several destinations each has its own status in its line, and the sentence and the button of S8 to S11, S13 and S14 are in the line they concern; a button answers for that destination alone+}
@ E3 edit
~ Task status | [-ST-1-]{+ST-1; with several destinations the most serious of theirs, and of equal ones that with the oldest last success+} | icon and word; for "Up to date" and "Up to date except …" also when the last check ended, "checked at 18:38" or, when that was not today, with the date; for every other status when the task was last up to date, if it ever was; it is the same after a restart

## Files

(none)
