**Requirement.** Write beside, check, then rename. "Compare with what was written" means that the bytes are counted and fingerprinted on their way; reading the drive again is the job of the check in R-HLT-003. The program asks Windows to write the copy through to the drive before it is renamed.

The original is closed as soon as its last byte is read, before the copy is flushed, so a slow drive keeps nobody from saving it. A time of C4 that passes while another run is going on is made up for right after that run; a run the user asks for starts the three times anew. The room a run needs is the most it takes at any moment: an earlier version still counts while its new one is written, and afterwards too if it is set aside (R-CPY-002).

A power cut between setting the earlier version aside and the rename leaves the real name empty for the moment. The earlier version is then among the set-aside files, and the next run copies the file again.

**Rationale.** A rename within a folder either happens or does not. A half-written file under its real name would look like a change next time and spread.

**Verification.** Core tests with a destination that fails after any number of bytes.
