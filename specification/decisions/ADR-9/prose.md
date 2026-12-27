**Context.** ADR-7 wants an installation for one user without administrator rights, and leaves the way open. MSIX is out for the prototype, because it needs a certificate.

**Decision.** The simplest thing that can be updated and removed cleanly: a folder that is copied by the program in it. No tool is added to the build.

**What a tool would bring.** One file to download instead of a folder, a compressed one, and code that has been tried on many computers. Their licences, looked up on 27 December 2026: Inno Setup has a licence of its own that allows any use; Velopack has the MIT License; WiX has the Microsoft Reciprocal License, and a maintenance fee for its finished downloads from users who earn money with it; NSIS has the zlib licence, with parts under the bzip2 and Common Public licences. None is GPL. Velopack would also be a package inside the app.

**Consequences.** None of these tools would remove the warning of Windows: that takes a signature. A signed MSIX package or the Microsoft Store stays the way for a production version, and is the developer's decision.
