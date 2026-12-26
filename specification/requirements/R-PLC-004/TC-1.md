---
id: TC-1
title: Order of steps
verifies: [C1, C2, C3, C5]
---

Given a run that is copying, when unplugging is asked for, then the calls are: stop, close handles, eject; and the message follows the confirmation.
Given a refused eject, then the message says that another program uses the drive.
After an eject, no run starts until an arrival.
