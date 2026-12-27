---
id: SCR-PLACE-01
title: Drives and places
status: active
version: 0.3.14
rev: 3
maturity: draft
area: PLACE
order: 90
kind: screen
serves: [F-PLC-1, F-PLC-2, F-PLC-3, F-HLT-2 (E4)]
satisfies: [F-PLC-2.AC3, F-PLC-3.AC4, F-PLC-3.AC2]
w: 1034
h: 636
hash: 15d757f71306
pins: [definition@0.4.2, design@0.3.19]
refs: [DLG-PLACE-01, SCR-HOME-02]
---

E1: Drive card | one per known drive | friendly name, partition name, serial number, size and free room while it is connected, connected or away since when, and the tasks that use it
E2: NAS card | one per network place | friendly name, connected or away since when, its network address, and the tasks that use it
E3: Unplug | on the card of a connected drive; disabled while it is being released | finishes the current file and releases the drive; a notification says when it can be unplugged (SCR-HOME-02.E3)
E4: Check this drive | — | reads every backed-up file and compares it; can be stopped and continued
E5: Add a drive | connected drives that are not known | opens DLG-PLACE-01
S1: state away: → grey, "Away since 3 November", with the year when it was another one, and "Away" alone when it was never seen
S2: state locked: BitLocker → "Away" and "“Home drive” is locked. Unlock it in Windows and BackSync carries on."
S3: state sign-in needed: the NAS refuses the sign-in → "The NAS “Nas” did not accept the user name or password. Sign in, or ask whoever looks after the NAS.", with a button "Sign in…" that opens the Windows sign-in
S4: state NAS refused by Windows: unsigned connections → explains that this NAS uses an older kind of connection that Windows blocks, because others could read or change what is sent, and says to look for an update of the NAS and to turn on the newer kind (SMB 3) in its settings
S5: state unsure: BackSync is not certain whether a connected drive is this one → names it and says so, and that "Update now" asks
S6: state empty: no drive or NAS is used → "BackSync does not use an external drive or a NAS yet."
S7: state unreadable: what BackSync knows could not be read → says so, and to close the window and open it again
S8: state being released: after "Unplug" → "BackSync finishes the current file and lets go of the drive. Wait until it says that the drive can be unplugged."
S9: state released: Windows has confirmed it → "Can be unplugged", until the drive is connected again
S10: state in use: Windows did not release the drive → "Another program is using “Home drive”, so do not unplug it yet. Close what is open on it, then click Unplug again."
S11: state still at work: BackSync itself did not finish in time → "BackSync has not let go of “Home drive” yet, so do not unplug it. Wait a moment, then click Unplug again."
I1: entry: "Drives and places"
I3: the cards change by themselves when a drive or the NAS comes or goes
I2: "Forget this drive…" says which tasks stop and that the files on the drive stay
A1: the serial number is read digit by digit
A2: each card is announced as one sentence: name and state
