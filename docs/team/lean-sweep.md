# The one-time lean sweep

Michael's lean rule (CLAUDE.md, "Lean codebase") asks for one sweep of the existing code. The
inventory is mechanical: `python scripts/find_duplicates.py` (2 pairs left; `HitRecord`/`HitEvent` stay two,
because Core can't hold live components) and `python scripts/find_unused.py`. Judge only what they flag.
Each batch is its own DONE:
- both test modes green and a short smoke run; `line_budget.py --tighten` run;
- lines before and after per folder;
- the list of merges and deletions.

Behaviour must not change. Each batch's limit is added lines; past it, stop and report.

**Batch 5: comments** (rule 8; limit 300, comment lines only).
- Remove dated notes ("Michael, 2026-…"), task and handoff references ("HANDOFF-M8 Task 99"), and
  any "used to" or "no longer" history.
- D-number references stay: they point at the authority, not at the past.

**Docs** (orchestrator). Delete each plan, handoff and pass sheet when its work closes. Lane files trim to
open work at each lane's next wake.
