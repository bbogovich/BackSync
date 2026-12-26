---
id: SCR-HOME-02.CR-1
target: SCR-HOME-02
kind: revision
version: 0.3.7
date: 2026-12-26
issue: "#9"
summary: "as built (#9): the status is worked out from stored facts and the clock, also during a run and after a restart; a late backup is named and notified"
pins: [definition@0.4.0]
from: 94c61944817a
to: 07032dfc4177
---

## Clauses

@ E1 edit
~ Icon | the most serious status of any task {+that is not paused +}(ST-1) | tick, circling arrows, question mark, [-triangle-]{+triangle,+} [-or-]{+cross,+} [-moon;-]{+moon or, when all are paused, two bars;+} the tooltip says it in words
@ E3 edit
~ Notification | see UXR-GEN-004 | title, one sentence, and a click opens the [-question-]{+question; "Your backup is late" names the original, the backup, the days and the next step, and a click opens SCR-HOME-01+}

## Files

(none)
