# The one-time lean sweep

Michael's lean rule (CLAUDE.md, "Lean codebase") asks for one sweep of the existing code. The
inventory is mechanical: `python scripts/find_duplicates.py` (2 pairs left; `HitRecord`/`HitEvent` stay two,
because Core can't hold live components) and
`python scripts/find_unused.py`. Judge only what they flag, plus rule 6's one known structural case.
Each batch is its own DONE:
- both test modes green and a short smoke run;
- `line_budget.py --tighten` run;
- lines before and after per folder;
- the list of merges and deletions.

Behaviour must not change. Each batch's limit is added lines; past it, stop and report.

**Batch 3: unused code** (10 added). Part 0 approved 2026-12-11.
- Delete `ChestScreen`'s `Abbreviate`, `DetailFor`, `AppendStat` and `LabelFor`, and the text builder only they use.
- The item menu's row says "Unlock" on a locked item, as `LabelFor` did.
- `RequestQuickEquipment` (D37) and `TryPrestige` (D24) stay: both are unbuilt, not unused, and on the M9 backlog.

**Batch 4: one signature-cast system** (rule 6). Part 0 approved 2026-12-11; after D63a-2, as two DONEs.
- **4a, the builder:** `CastFxBuilder`'s 17 makers become one. The four prefabs come out identical.
- **4b, the effects:** `SignatureFx` becomes the only class, playing a list of layers kept in each element's
  prefab. Fire's, Earth's, Air's and Ice's classes go, and Ice's tests join the other three's.
- Limit for both: 650 added .cs lines, at least 800 net removed.
- Ice's spikes run on the cast's clock instead of following the bolt; a hit still ends the row. Every
  element's unplaced pieces wait while a solo game is paused, as Ice's do.

**Batch 5: comments** (rule 8; limit 300, comment lines only).
- Remove dated notes ("Michael, 2026-…"), task and handoff references ("HANDOFF-M8 Task 99"), and
  any "used to" or "no longer" history.
- D-number references stay: they point at the authority, not at the past.

**Docs** (orchestrator). Delete each plan, handoff and pass sheet when its work closes. Lane files trim to
open work at each lane's next wake.
