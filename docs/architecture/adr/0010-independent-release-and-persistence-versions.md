---
status: accepted
recorded: 2026-11-28
---
# Separate release identity from persisted compatibility and concurrency

Umbrine has one product release version shared by its backend and portal artifacts. Gloaming
has an independent package lifecycle, consumed through exact versions and dependency locks.
The source commit identifies each build. Private workspace packages do not acquire independent
release trains. This avoids conflicting product numbers across the applications while keeping
library upgrades independently reviewable.

**Rationale: agreed on 28 November 2026.** Package/product versions cannot establish whether a
saved workflow is recoverable. Preserve explicit checkpoint contracts and payload schemas;
track compatible prompt and implementation revisions separately. Module migration histories
own database evolution and record versions own optimistic concurrency. A prompt correction must
not invalidate compatible pending reviews, and a package upgrade must not silently reinterpret
saved state. [Version handling](../implementation/03-version-handling.md) owns current mechanisms.

Keep the existing CLR assembly identity `1.0.0.0` independently of product versions because
native checkpoints contain assembly-qualified executor/message names. Product file and
informational versions still identify the release/build. This preserves type resolution rather
than claiming that every graph or payload remains compatible.
